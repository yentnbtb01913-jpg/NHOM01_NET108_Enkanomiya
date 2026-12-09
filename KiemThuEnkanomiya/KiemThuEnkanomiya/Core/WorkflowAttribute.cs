namespace KiemThuEnkanomiya.Core;

/// <summary>
/// Gắn ca test vào một workflow trong Config/Workflow.json (KichBanWorkflow.md).
/// VD: [Workflow("W08", "W08-T", "UC08")] = luồng Thuận của workflow W08, use case UC08.
/// Báo cáo dùng thuộc tính này để xếp ca vào phần "Kịch bản test của workflow" (Thuận / Nghịch).
/// Hàm test chạy nhiều bộ dữ liệu thuộc nhiều luồng thì gọi ReportRun.GanWorkflow(...) trong thân hàm.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class WorkflowAttribute : Attribute
{
    public string Ma { get; }
    public string Luong { get; }
    public string UseCase { get; }

    public WorkflowAttribute(string ma, string luong, string useCase = "")
    {
        Ma = ma;
        Luong = luong;
        UseCase = useCase;
    }
}
