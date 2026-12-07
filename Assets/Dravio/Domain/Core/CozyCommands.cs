namespace Dravio.Domain.Core
{
    // Cozy extras (Docs/DRAVIO_COZY_EXTRAS_SPEC.md): island props, focus sessions, radiant hatch. New commands only.

    /// <summary>Đặt một món trang trí ở (x, y, z) milimét, xoay <see cref="RotY"/> độ (bậc 45°).</summary>
    public sealed class PlaceIslandPropCommand : GameCommand
    {
        public PlaceIslandPropCommand(string requestId, string propId, int xMm, int yMm, int zMm, int rotY) : base(requestId)
        {
            PropId = propId; XMm = xMm; YMm = yMm; ZMm = zMm; RotY = rotY;
        }
        public string PropId { get; }
        public int XMm { get; }
        public int YMm { get; }
        public int ZMm { get; }
        public int RotY { get; }
        public override string Type => "placeIslandProp";
        internal override bool IsWellFormed() => IsId(PropId);
    }

    /// <summary>Gỡ món trang trí thứ <see cref="Index"/> (theo thứ tự trong save).</summary>
    public sealed class RemoveIslandPropCommand : GameCommand
    {
        public RemoveIslandPropCommand(string requestId, int index) : base(requestId) { Index = index; }
        public int Index { get; }
        public override string Type => "removeIslandProp";
        internal override bool IsWellFormed() => Index >= 0;
    }

    public sealed class StartFocusSessionCommand : GameCommand
    {
        public StartFocusSessionCommand(string requestId) : base(requestId) { }
        public override string Type => "startFocusSession";
        internal override bool IsWellFormed() => true;
    }

    /// <summary>Thoát phiên tập trung sớm: chỉ xóa phiên, không phạt.</summary>
    public sealed class CancelFocusSessionCommand : GameCommand
    {
        public CancelFocusSessionCommand(string requestId) : base(requestId) { }
        public override string Type => "cancelFocusSession";
        internal override bool IsWellFormed() => true;
    }

    /// <summary>Nhận giỏ quà khi phiên đã đủ 25 phút.</summary>
    public sealed class ClaimFocusSessionCommand : GameCommand
    {
        public ClaimFocusSessionCommand(string requestId) : base(requestId) { }
        public override string Type => "claimFocusSession";
        internal override bool IsWellFormed() => true;
    }

    public sealed class IslandPropPlaced : DomainEvent
    {
        public IslandPropPlaced(string propId, int xMm, int yMm, int zMm, int rotY, int index)
        {
            PropId = propId; XMm = xMm; YMm = yMm; ZMm = zMm; RotY = rotY; Index = index;
        }
        public override string Type => "islandPropPlaced";
        public string PropId { get; }
        public int XMm { get; }
        public int YMm { get; }
        public int ZMm { get; }
        public int RotY { get; }
        public int Index { get; }
    }

    public sealed class IslandPropRemoved : DomainEvent
    {
        public IslandPropRemoved(string propId, int index) { PropId = propId; Index = index; }
        public override string Type => "islandPropRemoved";
        public string PropId { get; }
        public int Index { get; }
    }

    public sealed class FocusSessionStarted : DomainEvent
    {
        public FocusSessionStarted(long startedAtMs, long endsAtMs) { StartedAtMs = startedAtMs; EndsAtMs = endsAtMs; }
        public override string Type => "focusSessionStarted";
        public long StartedAtMs { get; }
        public long EndsAtMs { get; }
    }

    public sealed class FocusSessionCancelled : DomainEvent
    {
        public override string Type => "focusSessionCancelled";
    }

    public sealed class FocusSessionCompleted : DomainEvent
    {
        public FocusSessionCompleted(long food, long foodTotal, long completed) { Food = food; FoodTotal = foodTotal; Completed = completed; }
        public override string Type => "focusSessionCompleted";
        /// <summary>30, hoặc 0 khi đã nhận đủ 8 giỏ trong ngày.</summary>
        public long Food { get; }
        public long FoodTotal { get; }
        public long Completed { get; }
    }

    /// <summary>Rồng vừa nở là Ánh Sắc (<see cref="Progression.RadiantRules"/>).</summary>
    public sealed class RadiantDragonHatched : DomainEvent
    {
        public RadiantDragonHatched(string dragonUid, int chancePermille) { DragonUid = dragonUid; ChancePermille = chancePermille; }
        public override string Type => "radiantDragonHatched";
        public string DragonUid { get; }
        public int ChancePermille { get; }
    }

    /// <summary>The player cleared a cloud-veil gate ("Vén mây"); remembered in playerProgress.clearedVeils.</summary>
    public sealed class ClearVeilGateCommand : GameCommand
    {
        public ClearVeilGateCommand(string requestId, string gateId) : base(requestId) { GateId = gateId; }
        public string GateId { get; }
        public override string Type => "clearVeilGate";
        internal override bool IsWellFormed() => IsId(GateId);
    }

    public sealed class VeilGateCleared : DomainEvent
    {
        public VeilGateCleared(string gateId) { GateId = gateId; }
        public override string Type => "veilGateCleared";
        public string GateId { get; }
    }
}
