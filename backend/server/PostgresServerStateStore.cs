using System;
using System.Data;
using System.Data.Common;
using System.Text.Json;

namespace Dravio.Server
{
    // Server-side only; inject a PostgreSQL DbConnection factory with trusted credentials.
    // No Unity dependency or bundled password. Each statement is a single atomic DB operation.
    // Provider-neutral ADO.NET contract, intended for Npgsql; provider integration test pending.
    public sealed class PostgresServerStateStore : IServerStateStore
    {
        readonly Func<DbConnection> factory;
        public PostgresServerStateStore(Func<DbConnection> factory)
        {this.factory=factory??throw new ArgumentNullException(nameof(factory));}
        static void Add(DbCommand cmd,string name,DbType type,object value)
        {
            var p=cmd.CreateParameter();p.ParameterName=name;p.DbType=type;p.Value=value;cmd.Parameters.Add(p);
        }
        object Execute(string sql,Guid account,long? expected=null,ServerRecord record=null)
        {
            if(account==Guid.Empty)throw new ArgumentException("Missing account");
            using var db=factory()??throw new InvalidOperationException("Missing connection");
            db.Open();
            using var cmd=db.CreateCommand();cmd.CommandText=sql;cmd.CommandTimeout=15;
            Add(cmd,"uid",DbType.Guid,account);
            if(expected.HasValue)Add(cmd,"expected",DbType.Int64,expected.Value);
            if(record!=null)Add(cmd,"record",DbType.String,JsonSerializer.Serialize(record));
            return cmd.ExecuteScalar();
        }
        public ServerRecord Read(Guid account)
        {
            var value=Execute("select dravio_private.server_record_read(@uid)",account);
            if(value==null||value==DBNull.Value)return null;
            if(value is not string json)throw new InvalidOperationException("Invalid record response");
            return JsonSerializer.Deserialize<ServerRecord>(json)??throw new InvalidOperationException("Missing record");
        }
        static bool Boolean(object value)=>value is bool b?b:throw new InvalidOperationException("Invalid CAS response");
        public bool TryCreate(Guid account,ServerRecord record)
        {
            if(record==null||record.Revision!=0)throw new ArgumentException("Invalid initial record");
            return Boolean(Execute("select dravio_private.server_record_create(@uid,cast(@record as jsonb))",account,record:record));
        }
        public bool CompareExchange(Guid account,ServerRecord expected,ServerRecord next)
        {
            if(expected==null||next==null||next.Revision!=checked(expected.Revision+1))throw new ArgumentException("Invalid successor");
            return Boolean(Execute("select dravio_private.server_record_cas(@uid,@expected,cast(@record as jsonb))",account,expected.Revision,next));
        }
    }
}
