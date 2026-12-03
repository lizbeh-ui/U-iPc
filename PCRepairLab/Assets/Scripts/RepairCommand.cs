namespace PcFixLab
{
    // Command: la entrada de UI y la colocación física pasan por las mismas reglas.
    public interface IRepairCommand { OperationResult Execute(SimulationSession session); }
    public sealed class PartRepairCommand : IRepairCommand
    {
        readonly PartKind kind;readonly RepairAction action;readonly string sku;
        public PartRepairCommand(PartKind kind,RepairAction action,string sku=null){this.kind=kind;this.action=action;this.sku=sku;}
        public OperationResult Execute(SimulationSession session)=>session.Perform(kind,action,sku);
    }
}
