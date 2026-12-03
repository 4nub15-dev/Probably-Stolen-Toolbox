using System;
using System.IO;
using ps_inventory_data_exporter;

internal static class ExportNoticeTests
{
    internal static void Run(Action<bool,string> check)
    {
        var notice = new ExportNotice();
        check(!notice.IsVisible(0), "no popup before export");
        string folder = Path.Combine(Path.GetTempPath(), "GameSlot4", "Saves");
        string filename = "11_30_12-41-06-GameDay54-1.json";
        string path = Path.Combine(folder, filename);
        notice.Show(path, false, 100);
        check(notice.IsVisible(100) && notice.IsVisible(104.999), "visible for five real seconds");
        check(!notice.IsVisible(105), "hidden at five seconds");
        check(notice.Text.Contains("Location: " + folder) && notice.Text.Contains("Filename: " + filename), "actual directory and collision filename retained");
        notice.Show(path, true, 110);
        check(notice.Text.Contains("capture warnings"), "incomplete capture is identified as saved with warnings");
        notice.Show(null, false, 112);
        check(notice.Text.Contains("Export Failed") && !notice.Text.Contains(filename), "failure replaces previous success");
        check(notice.IsVisible(116.999) && !notice.IsVisible(117), "new notice resets timer");
        notice.Clear();
        check(!notice.IsVisible(112), "cleared notice never draws");
    }
}
