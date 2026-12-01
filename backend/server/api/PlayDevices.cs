using Npgsql;
using NpgsqlTypes;

namespace Dravio.Server.Api;

public sealed record DeviceView(Guid DeviceId,string Platform,long LastSeenMs,bool Active);
public sealed record SecurityView(string Kind,Guid DeviceId,long AtMs);
public sealed record DeviceOverview(IReadOnlyList<DeviceView> Devices,IReadOnlyList<SecurityView> Events);
public sealed partial class PlaySessions
{
    public static bool ValidPlatform(string p)=>p is "editor" or "android" or "ios" or "windows" or "mac" or "linux" or "other";
    static void DeviceParam(NpgsqlCommand cmd,Guid? device)=>cmd.Parameters.AddWithValue("device",NpgsqlDbType.Uuid,(object)device??DBNull.Value);
    static bool RememberDevice(NpgsqlConnection db,NpgsqlTransaction tx,Guid uid,Guid device,string platform)
    {
        using(var check=Cmd(db,tx,"select exists(select 1 from dravio_private.play_device where user_id=@uid and device_id=@device),count(*) from dravio_private.play_device where user_id=@uid",uid))
        {
            DeviceParam(check,device);
            using var reader=check.ExecuteReader();reader.Read();
            if(!reader.GetBoolean(0)&&reader.GetInt64(1)>=5)return false;
        }
        using var cmd=Cmd(db,tx,"insert into dravio_private.play_device(user_id,device_id,platform) values(@uid,@device,@platform) on conflict(user_id,device_id) do update set last_seen=clock_timestamp(),platform=excluded.platform",uid);
        DeviceParam(cmd,device);cmd.Parameters.AddWithValue("platform",platform);cmd.ExecuteNonQuery();return true;
    }
    static void SetDevice(NpgsqlConnection db,NpgsqlTransaction tx,Guid uid,Guid? device)
    {
        using var cmd=Cmd(db,tx,"update dravio_private.play_session set device_id=@device where user_id=@uid",uid);DeviceParam(cmd,device);cmd.ExecuteNonQuery();
    }
    static void TouchDevice(NpgsqlConnection db,NpgsqlTransaction tx,Guid uid,Guid device)
    {
        using var cmd=Cmd(db,tx,"update dravio_private.play_device set last_seen=clock_timestamp() where user_id=@uid and device_id=@device and last_seen<clock_timestamp()-interval '1 minute'",uid);
        DeviceParam(cmd,device);cmd.ExecuteNonQuery();
    }
    static void Audit(NpgsqlConnection db,NpgsqlTransaction tx,Guid uid,string kind,Guid device)
    {
        using(var cmd=Cmd(db,tx,"insert into dravio_private.play_security_event(user_id,event_id,kind,device_id) values(@uid,@event,@kind,@device)",uid))
        {
            DeviceParam(cmd,device);cmd.Parameters.AddWithValue("event",Guid.NewGuid());cmd.Parameters.AddWithValue("kind",kind);cmd.ExecuteNonQuery();
        }
        using var prune=Cmd(db,tx,"delete from dravio_private.play_security_event where user_id=@uid and event_id in (select event_id from dravio_private.play_security_event where user_id=@uid order by at desc,event_id desc offset 20)",uid);
        prune.ExecuteNonQuery();
    }
    // Verified account may view remembered installs without owning the current play lease.
    public DeviceOverview Devices(Guid uid)
    {
        using var db=data.OpenConnection();using var tx=db.BeginTransaction();
        var row=Lock(db,tx,uid);
        var devices=new List<DeviceView>();var events=new List<SecurityView>();
        using(var cmd=Cmd(db,tx,"select device_id,platform,floor(extract(epoch from last_seen)*1000)::bigint from dravio_private.play_device where user_id=@uid order by last_seen desc,device_id",uid))
        using(var r=cmd.ExecuteReader())while(r.Read())devices.Add(new(r.GetGuid(0),r.GetString(1),r.GetInt64(2),row.Active&&row.Device==r.GetGuid(0)));
        using(var cmd=Cmd(db,tx,"select kind,device_id,floor(extract(epoch from at)*1000)::bigint from dravio_private.play_security_event where user_id=@uid order by at desc,event_id desc limit 20",uid))
        using(var r=cmd.ExecuteReader())while(r.Read())events.Add(new(r.GetString(0),r.GetGuid(1),r.GetInt64(2)));
        tx.Commit();return new(devices,events);
    }
    // Remove a remembered inactive install; it does not revoke Supabase Auth.
    // Can be called by a verified account even at the device cap; cannot evict active install.
    public string RemoveDevice(Guid uid,Guid device)
    {
        using var db=data.OpenConnection();using var tx=db.BeginTransaction();
        var row=Lock(db,tx,uid);
        if(row.Active&&row.Device==device){tx.Commit();return "activeDevice";}
        using(var cmd=Cmd(db,tx,"delete from dravio_private.play_device where user_id=@uid and device_id=@device",uid))
        {
            DeviceParam(cmd,device);
            if(cmd.ExecuteNonQuery()==0){tx.Commit();return "notFound";}
        }
        Audit(db,tx,uid,"removed",device);tx.Commit();return "removed";
    }
}
