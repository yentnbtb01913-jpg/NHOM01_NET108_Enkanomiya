using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;

namespace KiemThuEnkanomiya.Utilities;

public sealed record TestRunRow(
    string FullName,
    string TestName,
    string TestClass,
    string Outcome,
    string Error,
    string Screenshot,
    double DurationSeconds,
    DateTimeOffset CompletedAt,
    string KiemChungSql = "");

// Chi ghi trang thai that tu NUnit sau khi moi test chay xong.
public static class ReportRun
{
    private static readonly object Gate = new();
    private static readonly Dictionary<string, TestRunRow> Results = new();
    // Các dòng kiểm chứng SQL của từng ca (khóa = FullName), ghi trong lúc ca đang chạy.
    private static readonly Dictionary<string, List<string>> KiemChung = new();
    public static DateTimeOffset StartedAt { get; private set; } = DateTimeOffset.Now;

    public static void Start()
    {
        lock (Gate)
        {
            Results.Clear();
            KiemChung.Clear();
            StartedAt = DateTimeOffset.Now;
        }
    }

    /// <summary>
    /// Ghi một dòng kiểm chứng SQL cho ca đang chạy, VD "DonHangs #15: Đang phục vụ, Bàn 3 – khớp".
    /// Dòng này hiện trong báo cáo và lưu vào bảng KiemThu_KetQuaCa.
    /// </summary>
    public static void GhiKiemChung(string noiDung)
    {
        var ten = TestContext.CurrentContext.Test.FullName;
        lock (Gate)
        {
            if (!KiemChung.TryGetValue(ten, out var ds)) KiemChung[ten] = ds = new List<string>();
            ds.Add(noiDung);
        }
        Log.Info("[SQL] Kiểm chứng: " + noiDung);
    }

    public static void Record(double seconds, string? screenshot, string? overrideOutcome = null,
        string? overrideError = null)
    {
        var current = TestContext.CurrentContext;
        string fullName = current.Test.FullName;
        string outcome = overrideOutcome ?? current.Result.Outcome.Status.ToString();
        string message = overrideError ?? current.Result.Message ?? "";
        lock (Gate)
        {
            var kiemChung = KiemChung.TryGetValue(fullName, out var ds) ? string.Join(Environment.NewLine, ds) : "";
            var row = new TestRunRow(
                fullName, current.Test.Name, current.Test.ClassName ?? "", outcome,
                message, screenshot ?? "", Math.Max(0, seconds), DateTimeOffset.Now, kiemChung);
            // Loi SetUp da ghi truoc khong duoc bi lan TearDown ghi de thanh Passed.
            if (Results.TryGetValue(fullName, out var previous) &&
                previous.Outcome == "Failed" && row.Outcome != "Failed")
                row = previous;
            Results[fullName] = row;
        }
    }

    public static IReadOnlyList<TestRunRow> Completed()
    {
        lock (Gate) return Results.Values.OrderBy(x => x.TestClass)
            .ThenBy(x => x.TestName).ToList();
    }
}
