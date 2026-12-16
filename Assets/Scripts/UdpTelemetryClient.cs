using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(TelemetryExtractor))]
public sealed class UdpTelemetryClient : MonoBehaviour
{
    private TelemetryExtractor telemetry;
    private TelemetryUdpSession session;

    public bool IsConnected => session != null && session.IsConnected(Time.unscaledTime);
    public string State => IsConnected ? session.State : null;
    public string PredictedState => IsConnected ? session.PredictedState : null;
    public float Confidence => IsConnected ? session.Confidence : 0f;
    public event Action<string, string, float> OnStateReceived;

    private float cobaLagi;

    private void OnEnable()
    {
        if (gameObject.scene.name == "Safepoint")
        {
            enabled = false;
            return;
        }
        telemetry = GetComponent<TelemetryExtractor>();
        cobaLagi = 0f;
    }

    // Tunggu scene lama melepas port sebelum membuka sesi simulasi baru.
    private void BukaSesi()
    {
        session = new TelemetryUdpSession();
        try
        {
            session.Open();
            telemetry.OnWindowSampled += Send;
            PemainDesktop.OnAnyRestart += session.BeginRun;
        }
        catch (SocketException error)
        {
            session.Dispose();
            session = null;
            if (cobaLagi == 0f)
                Debug.LogWarning($"[AI] UDP 5006 belum tersedia, mencoba kembali. {error.Message}", this);
            cobaLagi = Time.unscaledTime + 1f;
        }
    }

    private void Send(float v, float omega, int c, int r)
    {
        try { session.Send(v, omega, c, r, telemetry.HesitationLook); }
        catch (SocketException error) { Debug.LogWarning($"[AI] UDP gagal kirim: {error.Message}", this); }
    }

    private void Update()
    {
        if (session == null)
        {
            if (Time.unscaledTime >= cobaLagi) BukaSesi();
            return;
        }
        if (!session.TryReceive(Time.unscaledTime)) return;
#if UNITY_EDITOR
        Debug.Log($"[AI UDP] state={State} | predicted_state={PredictedState} | confidence={Confidence:P2}", this);
#endif
        OnStateReceived?.Invoke(State, PredictedState, Confidence);
    }

    private void OnDisable()
    {
        if (telemetry != null) telemetry.OnWindowSampled -= Send;
        if (session != null) PemainDesktop.OnAnyRestart -= session.BeginRun;
        session?.Dispose();
        session = null;
    }
}

public sealed class TelemetryUdpSession : IDisposable
{
    private UdpClient socket;
    private long runId;
    private float lastReply = float.NegativeInfinity;
    public string State { get; private set; }
    public string PredictedState { get; private set; }
    public float Confidence { get; private set; }
    public bool IsConnected(float now) => now - lastReply <= 2.5f;

    public void Open()
    {
        BeginRun();
        socket = new UdpClient(new IPEndPoint(IPAddress.Loopback, 5006));
        socket.Connect(IPAddress.Loopback, 5005);
        socket.Client.Blocking = false;
    }

    public void BeginRun()
    {
        runId = Math.Max(DateTime.UtcNow.Ticks, runId + 1);
        lastReply = float.NegativeInfinity;
        State = PredictedState = null;
        Confidence = 0f;
    }

    public byte[] Encode(float v, float omega, int c, int r, bool hesitationLook = false)
    {
        string id = runId == 0 ? "" : $",\"run_id\":{runId}";
        string look = hesitationLook ? "true" : "false";
        return Encoding.UTF8.GetBytes(FormattableString.Invariant($"{{\"features\":[{v:F4},{omega:F4},{c},{r}],\"hesitation_look\":{look}{id}}}"));
    }

    public void Send(float v, float omega, int c, int r, bool hesitationLook)
    {
        byte[] packet = Encode(v, omega, c, r, hesitationLook);
        socket.Send(packet, packet.Length);
    }

    public bool TryReceive(float now)
    {
        try
        {
            if (!socket.Client.Poll(0, SelectMode.SelectRead)) return false;
            IPEndPoint sender = null;
            byte[] packet = socket.Receive(ref sender);
            return packet.Length <= 4096 && Accept(Encoding.UTF8.GetString(packet), now);
        }
        catch (SocketException error) when (error.SocketErrorCode is SocketError.ConnectionReset
            or SocketError.ConnectionRefused or SocketError.WouldBlock)
        {
            return false;
        }
    }

    private static bool Known(string label) => label is "Tenang" or "Ragu-Ragu" or "Panik";

    public bool Accept(string json, float now)
    {
        JObject reply;
        try { reply = JObject.Parse(json); }
        catch (JsonException) { return false; }

        if (runId != 0 && !JToken.DeepEquals(reply["run_id"], new JValue(runId))) return false;
        string state = reply["state"]?.ToString();
        string prediction = reply["predicted_state"]?.ToString();
        var score = reply["confidence"];
        if (!Known(state) || !Known(prediction) ||
            score?.Type is not (JTokenType.Float or JTokenType.Integer)) return false;
        double confidence = (double)score;
        if (!(confidence >= 0 && confidence <= 1)) return false;

        State = state;
        PredictedState = prediction;
        Confidence = (float)confidence;
        lastReply = now;
        return true;
    }

    public void Dispose() => socket?.Close();
}
