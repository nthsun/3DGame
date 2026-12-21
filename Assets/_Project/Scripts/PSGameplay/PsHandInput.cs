using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using UnityEngine;

namespace ShadowArena.PSGameplay
{
    // Receives the existing PS OpenCV/MediaPipe protocol. The Python process owns the webcam.
    internal sealed class PsHandInput : IDisposable
    {
        [Serializable]
        private sealed class Packet
        {
            public float h, v;
            public bool fire, skill;
        }

        private readonly object sync = new();
        private readonly TcpListener listener;
        private TcpClient client;
        private Packet latest;
        private bool skillEdge;
        private bool previousSkill;
        private bool closed;
        private long receivedAt;

        internal bool ClientConnected
        {
            get { lock (sync) return client != null; }
        }

        internal PsHandInput(int port)
        {
            listener = new TcpListener(IPAddress.Loopback, port);
            listener.Start();
            new System.Threading.Thread(Receive) { IsBackground = true, Name = "PS hand input" }.Start();
        }

        private void Receive()
        {
            while (true)
            {
                TcpClient connection;
                try { connection = listener.AcceptTcpClient(); }
                catch (SocketException) { return; }
                catch (ObjectDisposedException) { return; }
                catch (InvalidOperationException) { return; }

                using (connection)
                {
                    lock (sync)
                    {
                        if (closed) return;
                        client = connection;
                        previousSkill = false;
                    }

                    try
                    {
                        using var reader = new StreamReader(connection.GetStream());
                        var message = new char[256];
                        int length = 0;
                        for (int character; (character = reader.Read()) >= 0;)
                        {
                            if (character == '\n')
                            {
                                Store(new string(message, 0, length));
                                length = 0;
                            }
                            else if (length < message.Length) message[length++] = (char)character;
                            else break;
                        }
                    }
                    catch (IOException) { }
                    catch (SocketException) { }
                    catch (ObjectDisposedException) { }
                    finally
                    {
                        lock (sync)
                        {
                            client = null;
                            latest = null;
                            skillEdge = false;
                        }
                    }
                }
            }
        }

        private void Store(string message)
        {
            if (!message.Contains("\"h\"") || !message.Contains("\"v\"") ||
                !message.Contains("\"fire\"") || !message.Contains("\"skill\"")) return;
            Packet packet;
            try { packet = JsonUtility.FromJson<Packet>(message); }
            catch (ArgumentException) { return; }
            if (packet == null || !float.IsFinite(packet.h) || !float.IsFinite(packet.v)) return;

            lock (sync)
            {
                if (closed) return;
                long now = Stopwatch.GetTimestamp();
                // On reconnect or after an expired stream, require a fresh release before casting.
                if (latest == null || (now - receivedAt) / (double)Stopwatch.Frequency > .35)
                    previousSkill = packet.skill;
                skillEdge |= packet.skill && !previousSkill;
                previousSkill = packet.skill;
                latest = packet;
                receivedAt = now;
            }
        }

        internal bool Read(out Vector2 move, out bool fire, out bool skill)
        {
            lock (sync)
            {
                move = Vector2.zero;
                fire = skill = false;
                bool fresh = latest != null && (Stopwatch.GetTimestamp() - receivedAt) / (double)Stopwatch.Frequency <= .35;
                if (fresh)
                {
                    move = Vector2.ClampMagnitude(new Vector2(Mathf.Clamp(latest.h, -1f, 1f),
                        Mathf.Clamp(latest.v, -1f, 1f)), 1f);
                    fire = latest.fire;
                    skill = skillEdge;
                }
                skillEdge = false;
                return fresh;
            }
        }

        public void Dispose()
        {
            lock (sync)
            {
                if (closed) return;
                closed = true;
                client?.Close();
                listener.Stop();
                latest = null;
                skillEdge = false;
            }
        }
    }
}
