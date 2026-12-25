using System.Runtime.InteropServices;

/// <summary>網頁版的房號連線，實際工作在 web/net.js。電腦版沒有這條路，全部是空的。</summary>
public static class Room
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void MinguoNetGo(string what, string arg); [DllImport("__Internal")] static extern string MinguoNetText(string what); [DllImport("__Internal")] static extern int MinguoNetPoll(byte[] b, int max); [DllImport("__Internal")] static extern void MinguoNetSend(int id, byte[] b, int n);
#else
    static void MinguoNetGo(string what, string arg) { } static string MinguoNetText(string what) => ""; static int MinguoNetPoll(byte[] b, int max) => 0; static void MinguoNetSend(int id, byte[] b, int n) { }
#endif
    static readonly byte[] box = new byte[70000];
    /// <summary>空的、opening、open:房號、joining、joined、err:原因。</summary>
    public static string State => MinguoNetText("state"); public static string Invite => MinguoNetText("room"); public static string Name { get => MinguoNetText("name"); set => MinguoNetGo("name", value); } public static string Last => MinguoNetText("last"); public static bool CanShare => MinguoNetText("share") != "";
    public static void Go(string what, string arg = "") => MinguoNetGo(what, arg);
    public static void Send(int id, byte[] b) => MinguoNetSend(id, b, b.Length);
    /// <summary>拿下一件事：1 有人連上、2 收到資料、3 斷線。</summary>
    public static bool Next(out int kind, out int id, out byte[] data)
    {
        kind = id = 0; data = null; int n = MinguoNetPoll(box, box.Length); if (n < 5) return false; kind = box[0]; id = box[1] | box[2] << 8 | box[3] << 16 | box[4] << 24;
        data = new byte[n - 5]; System.Buffer.BlockCopy(box, 5, data, 0, n - 5); return true;
    }
}
