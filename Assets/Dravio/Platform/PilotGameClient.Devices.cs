using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Dravio.Persistence.Json;

namespace Dravio.Platform
{
    public sealed class PilotDevice
    {
        public Guid Id{get;} public string Platform{get;} public long LastSeenMs{get;} public bool Active{get;}
        internal PilotDevice(Guid id,string platform,long seen,bool active){Id=id;Platform=platform;LastSeenMs=seen;Active=active;}
    }
    public sealed class PilotSecurityEvent
    {
        public string Kind{get;} public Guid DeviceId{get;} public long AtMs{get;}
        internal PilotSecurityEvent(string kind,Guid id,long at){Kind=kind;DeviceId=id;AtMs=at;}
    }
    public sealed class PilotDevices
    {
        public IReadOnlyList<PilotDevice> Devices{get;} public IReadOnlyList<PilotSecurityEvent> Events{get;}
        internal PilotDevices(List<PilotDevice> devices,List<PilotSecurityEvent> events){Devices=devices.AsReadOnly();Events=events.AsReadOnly();}
    }
    public sealed partial class PilotGameClient
    {
        async Task<JsonObject> DeviceCall(HttpMethod method,string route,CancellationToken cancel)
        {
            using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancel))
            using(var req=new HttpRequestMessage(method,new Uri(origin,"/pilot/v1/"+route)))
            {
                timeout.CancelAfter(TimeSpan.FromSeconds(15));
                req.Headers.Authorization=new AuthenticationHeaderValue("Bearer",account.Token);
                using(var res=await http.SendAsync(req,HttpCompletionOption.ResponseHeadersRead,timeout.Token).ConfigureAwait(false))
                {
                    if((int)res.StatusCode!=200)throw new PilotProtocolException("Device request rejected");
                    if(res.Content.Headers.ContentLength>16384)throw new PilotProtocolException("Response too large");
                    using(var stream=await res.Content.ReadAsStreamAsync().ConfigureAwait(false))
                    using(var bytes=new MemoryStream())
                    {
                        var buffer=new byte[1024];int n;
                        while((n=await stream.ReadAsync(buffer,0,buffer.Length,timeout.Token).ConfigureAwait(false))>0)
                        {if(bytes.Length+n>16384)throw new PilotProtocolException("Response too large");bytes.Write(buffer,0,n);}
                        if(!JsonParser.TryParse(Encoding.UTF8.GetString(bytes.ToArray()),out var parsed)||!(parsed is JsonObject o))
                            throw new PilotProtocolException("Invalid device response");
                        return o;
                    }
                }
            }
        }
        static Guid DeviceId(JsonObject o)
        {
            if(!Guid.TryParse(Str(o,"deviceId"),out var id)||id==Guid.Empty)throw new PilotProtocolException("Invalid device ID");
            return id;
        }
        public async Task<PilotDevices> DevicesAsync(CancellationToken cancel=default)
        {
            var o=await DeviceCall(HttpMethod.Get,"devices",cancel).ConfigureAwait(false);
            if(!(o.Get("devices") is JsonArray ds)||ds.Count>5||!(o.Get("events") is JsonArray es)||es.Count>20)
                throw new PilotProtocolException("Invalid device list");
            var devices=new List<PilotDevice>();var events=new List<PilotSecurityEvent>();var ids=new HashSet<Guid>();int activeCount=0;
            foreach(var item in ds)
            {
                if(!(item is JsonObject d)||!(d.Get("active") is JsonBool active))throw new PilotProtocolException("Invalid device");
                var id=DeviceId(d);var p=Str(d,"platform");
                if(!ids.Add(id)||(active.Value&&++activeCount>1)||!(p=="editor"||p=="android"||p=="ios"||p=="windows"||p=="mac"||p=="linux"||p=="other"))
                    throw new PilotProtocolException("Invalid device metadata");
                long ms=Number(d,"lastSeenMs");if(ms>253402300799999L)throw new PilotProtocolException("Invalid device time");
                devices.Add(new PilotDevice(id,p,ms,active.Value));
            }
            foreach(var item in es)
            {
                if(!(item is JsonObject e))throw new PilotProtocolException("Invalid event");
                var kind=Str(e,"kind");long ms=Number(e,"atMs");
                if(!(kind=="acquired"||kind=="transferred"||kind=="released"||kind=="removed")||ms>253402300799999L)throw new PilotProtocolException("Invalid event metadata");
                events.Add(new PilotSecurityEvent(kind,DeviceId(e),ms));
            }
            return new PilotDevices(devices,events);
        }
        public async Task RemoveDeviceAsync(Guid id,CancellationToken cancel=default)
        {
            if(id==Guid.Empty)throw new ArgumentException("Missing device");
            var result=await DeviceCall(HttpMethod.Delete,"devices/"+id.ToString("D"),cancel).ConfigureAwait(false);
            if(Str(result,"status")!="removed")throw new PilotProtocolException("Removal not confirmed");
        }
    }
}
