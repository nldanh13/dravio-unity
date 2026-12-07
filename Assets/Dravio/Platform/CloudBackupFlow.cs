using System;
using Dravio.Persistence;

namespace Dravio.Platform
{
    /// <summary>Explicit, account-scoped backup review. No IO or implicit writes.</summary>
    public sealed class CloudBackupFlow
    {
        public CloudAccount Account{get;}
        public bool HasRead{get;private set;}
        public CloudSnapshot Snapshot{get;private set;}
        public CloudUpload Pending{get;private set;}
        public CloudBackupFlow(CloudAccount account){Account=account??throw new ArgumentNullException(nameof(account));}
        public void Observe(CloudSnapshot snapshot)
        {
            Snapshot=snapshot;HasRead=true;Pending=null;
        }
        public CloudUpload Prepare(string payload,Guid request)
        {
            if(!HasRead||Pending!=null)throw new InvalidOperationException("Read and review cloud first");
            var parsed=SaveFile.Parse(payload);
            if(!parsed.Ok||parsed.Save.MigratedFrom.HasValue||request==Guid.Empty)throw new ArgumentException("Invalid backup");
            Pending=new CloudUpload(Account.UserId,Snapshot?.Revision??0,request,payload,parsed.Save.State.SaveId);
            return Pending;
        }
        public void CancelPrepared(){Pending=null;}
        public void Complete(CloudUpload sent,CloudWriteResult result)
        {
            if(sent==null||!ReferenceEquals(sent,Pending)||sent.UserId!=Account.UserId)throw new InvalidOperationException("Stale upload");
            if(result.Status==CloudWriteStatus.Saved)
            {
                if(result.Revision!=sent.Expected+1)throw new InvalidOperationException("Unexpected revision");
                Snapshot=new CloudSnapshot(result.Revision,sent.Payload);HasRead=true;
            }
            else {Snapshot=null;HasRead=false;}
            Pending=null;
        }
    }
    public sealed class CloudUpload
    {
        internal CloudUpload(Guid userId,long expected,Guid id,string payload,string saveId)
        {UserId=userId;Expected=expected;RequestId=id;Payload=payload;SaveId=saveId;}
        public Guid UserId{get;}
        public long Expected{get;}
        public Guid RequestId{get;}
        public string Payload{get;}
        public string SaveId{get;}
    }
}
