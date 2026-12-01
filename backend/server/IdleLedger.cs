using System;
using Dravio.Domain;
using Dravio.Domain.Biology;
using Dravio.Domain.World;
using Dravio.Domain.Progression;

namespace Dravio.Server
{
    // Restricted pilot: only Origin Meadow, no expedition/breeding/care commands or imported state.
    // Capacity from design spec tier 1: 180 G. No claim to final multi-habitat balance.
    // Time budget is shared across all successful commands since last collection, not reset by Refresh.
    public sealed record IdleLedger(long StoredMicro,long Remainder,long AccruedMs)
    {
        public const long CapMicro=180_000_000;
        public const long WindowMs=43_200_000;
        public static IdleLedger Empty=>new(0,0,0);
        public static IdleLedger Accrue(IdleLedger ledger,GameState before,long now)
        {
            if(ledger==null||ledger.StoredMicro<0||ledger.StoredMicro>CapMicro||
                ledger.Remainder<0||ledger.Remainder>=Lifecycle.RemainderScale||
                ledger.AccruedMs<0||ledger.AccruedMs>WindowMs)
                throw new InvalidOperationException("Invalid trusted ledger");
            long elapsed=Math.Min(WindowMs-ledger.AccruedMs,Math.Max(0,now-before.Clock.LastProcessedAtMs));
            long stored=ledger.StoredMicro,rem=ledger.Remainder;
            bool producing=false;
            foreach(var dragon in before.Dragons)
            {
                if(!Placement.IsProducing(before,dragon))continue;
                if(dragon.Location.HabitatId!="origin_meadow")
                    throw new InvalidOperationException("Habitat not enabled in pilot");
                producing=true;
                var result=Lifecycle.AdvanceDragon(dragon,elapsed,true,AdvanceMode.Offline,rem,
                    HabitatTiers.GoldPercent(HabitatTiers.TierOf(before,dragon)));
                stored=Math.Min(CapMicro,checked(stored+result.GoldMicro));
                rem=stored==CapMicro?0:result.Remainder;
            }
            // No production while waiting for the first egg, or when every slot is disabled.
            return new(stored,rem,ledger.AccruedMs+(producing?elapsed:0));
        }
    }
}
