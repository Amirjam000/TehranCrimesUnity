using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using TehranCrimes.Core;

namespace TehranCrimes.Network
{
    [Serializable]
    public class LanServerInfo
    {
        public string type = "PONG";
        public string game = "TehranCrimesUnity";
        public string room = "Tehran Server";
        public string mode = "freeroam";
        public string spawn = "azadi";
        public string ip = "127.0.0.1";
        public int port = GameCatalog.GamePort;
        public int players = 1;
        public int maxPlayers = 16;
        public int pingMs = 5;
    }

    [Serializable]
    public class LanPacket
    {
        public string type;
        public string from;
        public string id;
        public string name;
        public string character;
        public string room;
        public string mode;
        public string text;
        public string action;
        public string prop;
        public string weapon;
        public string veh;
        public float x, y, z, yaw;
    }

    /// <summary>
    /// Native C# Port 7000 Multiplayer Server, UDP Discovery, HTTP JSON API (/api/info)
    /// and High-Speed Parallel /24 Wi-Fi Subnet Scanner for Android & PC!
    /// </summary>
    public class LanPort7000Manager : MonoBehaviour
    {
        public static LanPort7000Manager Instance { get; private set; }
        public const int Port = GameCatalog.GamePort;
        private const string UdpMagic = "TCO_DISCOVER_7000";

        public event Action<int, string> OnScanProgress;
        public event Action<LanServerInfo> OnServerFound;
        public event Action<List<LanServerInfo>> OnScanFinished;
        public event Action<LanPacket> OnPacketReceived;
        public event Action<string> OnStatusChanged;

        public string Mode { get; private set; } = "offline"; // offline | host | client
        public string RoomName { get; private set; } = "Tehran Unity LAN";
        public string RoomMode { get; set; } = "freeroam";
        public string MyId { get; private set; } = "local";
        public string HostIp { get; private set; } = "";
        public int PlayerCount => Mode == "host" ? (_clients.Count + 1) : 1;

        private TcpListener _listener;
        private UdpClient _udpListener;
        private CancellationTokenSource _cts;
        private readonly ConcurrentDictionary<string, StreamWriter> _clients = new ConcurrentDictionary<string, StreamWriter>();
        private int _nextId;

        private TcpClient _clientTcp;
        private StreamWriter _clientWriter;
        private readonly ConcurrentQueue<Action> _mainQueue = new ConcurrentQueue<Action>();

        private void Awake()
        {
            Instance = this;
        }

        private void Update()
        {
            while (_mainQueue.TryDequeue(out var act)) act?.Invoke();
        }

        private void OnDestroy()
        {
            StopAll();
        }

        public string GetLocalIPv4()
        {
            string fallback = "127.0.0.1";
            try
            {
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (var ua in ni.GetIPProperties().UnicastAddresses)
                    {
                        if (ua.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ua.Address))
                        {
                            string ip = ua.Address.ToString();
                            if (ip.StartsWith("192.168.") || ip.StartsWith("10.") || ip.StartsWith("172.")) return ip;
                            fallback = ip;
                        }
                    }
                }
            }
            catch { }
            return fallback;
        }

        public string GetSubnetBase(string ip)
        {
            var p = ip.Split('.');
            return p.Length == 4 ? $"{p[0]}.{p[1]}.{p[2]}" : "192.168.1";
        }

        private LanServerInfo BuildInfo() => new LanServerInfo
        {
            room = RoomName,
            mode = RoomMode,
            spawn = GameCatalog.Profile.SpawnId,
            ip = GetLocalIPv4(),
            port = Port,
            players = _clients.Count + 1,
            maxPlayers = 16
        };

        public bool StartHost(string room, string mode)
        {
            StopAll();
            RoomName = string.IsNullOrWhiteSpace(room) ? "Tehran Unity Server" : room.Trim();
            RoomMode = mode;
            MyId = "host";
            _cts = new CancellationTokenSource();
            var ct = _cts.Token;

            try
            {
                _listener = new TcpListener(IPAddress.Any, Port);
                _listener.Start();
                Mode = "host";
                HostIp = GetLocalIPv4();
                Task.Run(() => HostAcceptLoop(ct), ct);
                Task.Run(() => UdpResponderLoop(ct), ct);
                OnStatusChanged?.Invoke($"Host {HostIp}:{Port}");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Host Port 7000 failed: " + ex.Message);
                StopAll();
                return false;
            }
        }

        private async Task UdpResponderLoop(CancellationToken ct)
        {
            try
            {
                _udpListener = new UdpClient(Port) { EnableBroadcast = true };
                while (!ct.IsCancellationRequested)
                {
                    var res = await _udpListener.ReceiveAsync();
                    string txt = Encoding.UTF8.GetString(res.Buffer).Trim();
                    if (txt.StartsWith(UdpMagic))
                    {
                        byte[] reply = Encoding.UTF8.GetBytes(JsonUtility.ToJson(BuildInfo()));
                        await _udpListener.SendAsync(reply, reply.Length, res.RemoteEndPoint);
                    }
                }
            }
            catch { }
        }

        private async Task HostAcceptLoop(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested && _listener != null)
            {
                try
                {
                    var tcp = await _listener.AcceptTcpClientAsync();
                    tcp.NoDelay = true;
                    _ = Task.Run(() => HandleHostPeer(tcp, ct), ct);
                }
                catch { break; }
            }
        }

        private async Task HandleHostPeer(TcpClient tcp, CancellationToken ct)
        {
            string cid = null;
            try
            {
                using (tcp)
                using (var ns = tcp.GetStream())
                using (var reader = new StreamReader(ns, Encoding.UTF8))
                using (var writer = new StreamWriter(ns, Encoding.UTF8) { AutoFlush = true })
                {
                    string first = await reader.ReadLineAsync();
                    if (string.IsNullOrEmpty(first)) return;

                    // Built-in HTTP REST API on Port 7000 (/api/info)!
                    if (first.StartsWith("GET ") || first.StartsWith("OPTIONS "))
                    {
                        string body = JsonUtility.ToJson(BuildInfo());
                        byte[] bodyBytes = Encoding.UTF8.GetBytes(body);
                        string hdr = $"HTTP/1.1 200 OK\r\nContent-Type: application/json; charset=utf-8\r\nAccess-Control-Allow-Origin: *\r\nContent-Length: {bodyBytes.Length}\r\nConnection: close\r\n\r\n";
                        byte[] hBytes = Encoding.UTF8.GetBytes(hdr);
                        await ns.WriteAsync(hBytes, 0, hBytes.Length, ct);
                        await ns.WriteAsync(bodyBytes, 0, bodyBytes.Length, ct);
                        return;
                    }

                    var p0 = JsonUtility.FromJson<LanPacket>(first);
                    if (p0 == null) return;
                    if (p0.type == "PING")
                    {
                        await writer.WriteLineAsync(JsonUtility.ToJson(BuildInfo()));
                        return;
                    }
                    if (p0.type != "JOIN") return;

                    cid = "p_" + Interlocked.Increment(ref _nextId);
                    _clients[cid] = writer;
                    await writer.WriteLineAsync(JsonUtility.ToJson(new LanPacket { type = "WELCOME", id = cid, room = RoomName, mode = RoomMode }));

                    var joinPkt = new LanPacket { type = "PLAYER_JOIN", id = cid, name = p0.name, character = p0.character };
                    string joinJson = JsonUtility.ToJson(joinPkt);
                    BroadcastRaw(joinJson, cid);
                    _mainQueue.Enqueue(() => OnPacketReceived?.Invoke(joinPkt));

                    while (!ct.IsCancellationRequested && tcp.Connected)
                    {
                        string line = await reader.ReadLineAsync();
                        if (line == null) break;
                        var pkt = JsonUtility.FromJson<LanPacket>(line);
                        if (pkt == null) continue;
                        pkt.from = cid;
                        string relay = JsonUtility.ToJson(pkt);
                        BroadcastRaw(relay, cid);
                        _mainQueue.Enqueue(() => OnPacketReceived?.Invoke(pkt));
                    }
                }
            }
            catch { }
            finally
            {
                if (cid != null && _clients.TryRemove(cid, out _))
                {
                    var lv = new LanPacket { type = "PLAYER_LEAVE", id = cid };
                    BroadcastRaw(JsonUtility.ToJson(lv), cid);
                    _mainQueue.Enqueue(() => OnPacketReceived?.Invoke(lv));
                }
            }
        }

        private void BroadcastRaw(string jsonLine, string excludeId = null)
        {
            foreach (var kv in _clients)
            {
                if (kv.Key == excludeId) continue;
                try { kv.Value.WriteLine(jsonLine); } catch { }
            }
        }

        public void ConnectToHost(string ip, int port = Port)
        {
            StopAll();
            HostIp = ip.Trim();
            _cts = new CancellationTokenSource();
            var ct = _cts.Token;
            Mode = "client";

            Task.Run(async () =>
            {
                try
                {
                    _clientTcp = new TcpClient { NoDelay = true };
                    await _clientTcp.ConnectAsync(HostIp, port);
                    using (var ns = _clientTcp.GetStream())
                    using (var reader = new StreamReader(ns, Encoding.UTF8))
                    using (var writer = new StreamWriter(ns, Encoding.UTF8) { AutoFlush = true })
                    {
                        _clientWriter = writer;
                        await writer.WriteLineAsync(JsonUtility.ToJson(new LanPacket
                        {
                            type = "JOIN",
                            name = GameCatalog.Profile.PlayerName,
                            character = GameCatalog.Profile.CharacterId
                        }));
                        _mainQueue.Enqueue(() => OnStatusChanged?.Invoke($"Connected {HostIp}:{port}"));

                        while (!ct.IsCancellationRequested && _clientTcp.Connected)
                        {
                            string line = await reader.ReadLineAsync();
                            if (line == null) break;
                            var pkt = JsonUtility.FromJson<LanPacket>(line);
                            if (pkt == null) continue;
                            if (pkt.type == "WELCOME") MyId = pkt.id;
                            _mainQueue.Enqueue(() => OnPacketReceived?.Invoke(pkt));
                        }
                    }
                }
                catch { }
                finally
                {
                    _mainQueue.Enqueue(StopAll);
                }
            }, ct);
        }

        public void SendPacket(LanPacket pkt)
        {
            if (Mode == "offline") return;
            if (Mode == "host")
            {
                pkt.from = "host";
                BroadcastRaw(JsonUtility.ToJson(pkt));
            }
            else if (Mode == "client" && _clientWriter != null)
            {
                try { _clientWriter.WriteLine(JsonUtility.ToJson(pkt)); } catch { }
            }
        }

        /// <summary>
        /// Scans all 254 IPs in the connected Wi-Fi / Hotspot /24 subnet on Port 7000 + UDP Broadcast!
        /// </summary>
        public void StartWifiScan()
        {
            string localIp = GetLocalIPv4();
            string sub = GetSubnetBase(localIp);
            string cidr = sub + ".0/24";
            _mainQueue.Enqueue(() => OnScanProgress?.Invoke(2, cidr));

            Task.Run(async () =>
            {
                var found = new ConcurrentDictionary<string, LanServerInfo>();

                // Fast UDP Broadcast probe on Port 7000
                _ = Task.Run(async () =>
                {
                    try
                    {
                        using (var udp = new UdpClient { EnableBroadcast = true })
                        {
                            byte[] magic = Encoding.UTF8.GetBytes(UdpMagic);
                            await udp.SendAsync(magic, magic.Length, new IPEndPoint(IPAddress.Broadcast, Port));
                            await udp.SendAsync(magic, magic.Length, new IPEndPoint(IPAddress.Parse(sub + ".255"), Port));
                            udp.Client.ReceiveTimeout = 900;
                            var endAt = DateTime.UtcNow.AddMilliseconds(950);
                            while (DateTime.UtcNow < endAt)
                            {
                                var r = await udp.ReceiveAsync();
                                string sip = r.RemoteEndPoint.Address.ToString();
                                var info = JsonUtility.FromJson<LanServerInfo>(Encoding.UTF8.GetString(r.Buffer));
                                if (info != null && found.TryAdd(sip, info))
                                {
                                    info.ip = sip; info.port = Port; info.pingMs = 4;
                                    _mainQueue.Enqueue(() => OnServerFound?.Invoke(info));
                                }
                            }
                        }
                    }
                    catch { }
                });

                // Parallel TCP /24 Sweep (64 concurrent probes, 350ms timeout -> ~1.5s full Wi-Fi range scan!)
                var sem = new SemaphoreSlim(64);
                int scanned = 0;
                var tasks = new List<Task>(254);
                for (int host = 1; host <= 254; host++)
                {
                    string targetIp = $"{sub}.{host}";
                    tasks.Add(Task.Run(async () =>
                    {
                        await sem.WaitAsync();
                        try
                        {
                            if (!found.ContainsKey(targetIp))
                            {
                                var srv = await ProbeTcp7000(targetIp);
                                if (srv != null && found.TryAdd(targetIp, srv))
                                    _mainQueue.Enqueue(() => OnServerFound?.Invoke(srv));
                            }
                        }
                        finally
                        {
                            sem.Release();
                            int done = Interlocked.Increment(ref scanned);
                            if (done % 12 == 0 || done == 254)
                                _mainQueue.Enqueue(() => OnScanProgress?.Invoke(Mathf.Clamp((done * 100) / 254, 1, 100), cidr));
                        }
                    }));
                }
                await Task.WhenAll(tasks);
                var list = new List<LanServerInfo>(found.Values);
                _mainQueue.Enqueue(() => OnScanFinished?.Invoke(list));
            });
        }

        private async Task<LanServerInfo> ProbeTcp7000(string ip)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                using (var tcp = new TcpClient())
                {
                    var connectTask = tcp.ConnectAsync(ip, Port);
                    if (await Task.WhenAny(connectTask, Task.Delay(350)) != connectTask || !tcp.Connected) return null;
                    using (var ns = tcp.GetStream())
                    using (var w = new StreamWriter(ns, Encoding.UTF8) { AutoFlush = true })
                    using (var r = new StreamReader(ns, Encoding.UTF8))
                    {
                        await w.WriteLineAsync("{\"type\":\"PING\"}");
                        var readTask = r.ReadLineAsync();
                        if (await Task.WhenAny(readTask, Task.Delay(450)) != readTask) return null;
                        string line = readTask.Result;
                        if (string.IsNullOrEmpty(line)) return null;
                        var info = JsonUtility.FromJson<LanServerInfo>(line);
                        if (info == null) return null;
                        info.ip = ip; info.port = Port; info.pingMs = Mathf.Max(1, (int)sw.ElapsedMilliseconds);
                        return info;
                    }
                }
            }
            catch { return null; }
        }

        public void StopAll()
        {
            try { _cts?.Cancel(); } catch { }
            try { _listener?.Stop(); } catch { }
            try { _udpListener?.Close(); } catch { }
            try { _clientTcp?.Close(); } catch { }
            _clients.Clear();
            _listener = null; _udpListener = null; _clientTcp = null; _clientWriter = null;
            if (Mode != "offline")
            {
                Mode = "offline";
                OnStatusChanged?.Invoke("Offline");
            }
        }
    }
}
