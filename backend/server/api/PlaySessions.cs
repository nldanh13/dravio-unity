using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using Dravio.Domain.Core;
using Npgsql;
using NpgsqlTypes;

namespace Dravio.Server.Api;

public sealed record PlayLease(string Status,long Generation);
public sealed class PlaySessionLost:Exception {}
public sealed partial class PlaySessions
{
    readonly NpgsqlDataSource data;
    readonly IClock clock;
    public PlaySessions(NpgsqlDataSource data,IClock clock){this.data=data;this.clock=clock;}
    public static string Hash(string key)
    {
        if(key==null||key.Length!=64||key.Any(c=>!(c>='0'&&c<='9'||c>='a'&&c<='f')))return null;
        return Convert.ToHexString(SHA256.HashData(Convert.FromHexString(key))).ToLowerInvariant();
    }
    static NpgsqlCommand Cmd(NpgsqlConnection db,NpgsqlTransaction tx,string sql,Guid uid)
    {
        var cmd=new NpgsqlCommand(sql,db,tx){CommandTimeout=15};
        cmd.Parameters.AddWithValue("uid",NpgsqlDbType.Uuid,uid);return cmd;
    }
    static (long Generation,string Hash,bool Active,Guid? Device) Lock(NpgsqlConnection db,NpgsqlTransaction tx,Guid uid)
    {
        using(var add=Cmd(db,tx,"insert into dravio_private.play_session(user_id) values(@uid) on conflict(user_id) do nothing",uid))
            add.ExecuteNonQuery();
        // Lock first, then evaluate expiry with database wall time after any wait.
        using(var gate=Cmd(db,tx,"select generation from dravio_private.play_session where user_id=@uid for update",uid))
            gate.ExecuteScalar();
        using var cmd=Cmd(db,tx,"select generation,key_hash,expires_at>clock_timestamp(),device_id from dravio_private.play_session where user_id=@uid",uid);
        using var row=cmd.ExecuteReader();
        if(!row.Read())throw new InvalidOperationException("Missing lease");
        return(row.GetInt64(0),row.IsDBNull(1)?null:row.GetString(1),row.GetBoolean(2),row.IsDBNull(3)?null:row.GetGuid(3));
    }
    static void Update(NpgsqlConnection db,NpgsqlTransaction tx,Guid uid,long generation,string hash)
    {
        using var cmd=Cmd(db,tx,"update dravio_private.play_session set generation=@g,key_hash=@h,expires_at=case when @h is null then '-infinity'::timestamptz else clock_timestamp()+interval '5 minutes' end where user_id=@uid",uid);
        cmd.Parameters.AddWithValue("g",NpgsqlDbType.Bigint,generation);
        cmd.Parameters.AddWithValue("h",NpgsqlDbType.Text,(object)hash??DBNull.Value);
        cmd.ExecuteNonQuery();
    }
    public PlayLease Acquire(Guid uid,string hash,long? takeoverGeneration,Guid device,string platform)
    {
        using var db=data.OpenConnection();using var tx=db.BeginTransaction();
        var row=Lock(db,tx,uid);
        // A retry by the winning key renews the same lease, never increments generation.
        if(row.Active&&row.Hash==hash&&row.Device==device){Update(db,tx,uid,row.Generation,hash);TouchDevice(db,tx,uid,device);tx.Commit();return new("active",row.Generation);}
        if(takeoverGeneration.HasValue&&takeoverGeneration.Value!=row.Generation||
            row.Active&&!takeoverGeneration.HasValue)
        {tx.Commit();return new("occupied",row.Generation);}
        if(!RememberDevice(db,tx,uid,device,platform)){tx.Commit();return new("deviceLimit",row.Generation);}
        long gen=checked(row.Generation+1);
        Update(db,tx,uid,gen,hash);SetDevice(db,tx,uid,device);
        Audit(db,tx,uid,row.Active?"transferred":"acquired",device);
        tx.Commit();return new("active",gen);
    }
    public PlayLease Release(Guid uid,string hash)
    {
        using var db=data.OpenConnection();using var tx=db.BeginTransaction();
        var row=Lock(db,tx,uid);
        if(!row.Active||row.Hash!=hash||!row.Device.HasValue)throw new PlaySessionLost();
        Update(db,tx,uid,row.Generation,null);SetDevice(db,tx,uid,null);
        if(row.Device.HasValue)Audit(db,tx,uid,"released",row.Device.Value);
        tx.Commit();return new("released",row.Generation);
    }
    public T WithLease<T>(Guid uid,string hash,Func<ServerCommandCore,T> action)
    {
        using var db=data.OpenConnection();using var tx=db.BeginTransaction();
        var row=Lock(db,tx,uid);
        if(!row.Active||row.Hash!=hash||!row.Device.HasValue)throw new PlaySessionLost();
        // Every operation including read, enrollment and CAS shares the lease row lock.
        // No network authentication is performed inside the transaction.
        var core=new ServerCommandCore(new TransactionStore(db,tx,uid),clock);
        T result=action(core);
        Update(db,tx,uid,row.Generation,hash);TouchDevice(db,tx,uid,row.Device.Value);
        tx.Commit();return result;
    }
    public PlayLease Heartbeat(Guid uid,string hash)
    {
        using var db=data.OpenConnection();using var tx=db.BeginTransaction();
        var row=Lock(db,tx,uid);
        if(!row.Active||row.Hash!=hash||!row.Device.HasValue)throw new PlaySessionLost();
        Update(db,tx,uid,row.Generation,hash);TouchDevice(db,tx,uid,row.Device.Value);tx.Commit();return new("active",row.Generation);
    }
    sealed class TransactionStore:NpgsqlStoreBase,IServerStateStore
    {
        readonly Guid uid;
        public TransactionStore(NpgsqlConnection db,NpgsqlTransaction tx,Guid uid):base(db,tx){this.uid=uid;}
        void Check(Guid account){if(account!=uid)throw new InvalidOperationException("Wrong account");}
        public ServerRecord Read(Guid account){Check(account);var v=Exec("select dravio_private.server_record_read(@uid)",uid);return v==null||v==DBNull.Value?null:JsonSerializer.Deserialize<ServerRecord>((string)v);}
        public bool TryCreate(Guid account,ServerRecord r){Check(account);return (bool)Exec("select dravio_private.server_record_create(@uid,cast(@record as jsonb))",uid,record:r);}
        public bool CompareExchange(Guid account,ServerRecord old,ServerRecord next){Check(account);return (bool)Exec("select dravio_private.server_record_cas(@uid,@expected,cast(@record as jsonb))",uid,old.Revision,next);}
    }
    abstract class NpgsqlStoreBase
    {
        readonly NpgsqlConnection db;readonly NpgsqlTransaction tx;
        protected NpgsqlStoreBase(NpgsqlConnection db,NpgsqlTransaction tx){this.db=db;this.tx=tx;}
        protected object Exec(string sql,Guid uid,long? expected=null,ServerRecord record=null)
        {
            using var cmd=Cmd(db,tx,sql,uid);
            if(expected.HasValue)cmd.Parameters.AddWithValue("expected",NpgsqlDbType.Bigint,expected.Value);
            if(record!=null)cmd.Parameters.AddWithValue("record",NpgsqlDbType.Text,JsonSerializer.Serialize(record));
            return cmd.ExecuteScalar();
        }
    }
}
