using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace ResourceMapLauncher
{
    /// <summary>本地地图服务的监听配置，持久化在 state/server_settings.json。</summary>
    [DataContract]
    public class ServerSettings
    {
        public const string DefaultHost = "127.0.0.1";
        public const int DefaultPort = 8791;

        [DataMember(Name = "host")] public string? host { get; set; }
        [DataMember(Name = "port")] public int port { get; set; }

        public static ServerSettings CreateDefault() =>
            new ServerSettings { host = DefaultHost, port = DefaultPort };

        public string BaseUrl => "http://" + (host ?? DefaultHost) + ":" + port;

        public static string GetPath(string root) => Path.Combine(root, "state", "server_settings.json");

        public static ServerSettings Load(string root)
        {
            try
            {
                var path = GetPath(root);
                if (File.Exists(path))
                {
                    using var fs = File.OpenRead(path);
                    var dto = (ServerSettings?)new DataContractJsonSerializer(typeof(ServerSettings)).ReadObject(fs);
                    if (dto != null && IsValid(dto))
                    {
                        dto.host = NormalizeHost(dto.host!);
                        return dto;
                    }
                }
            }
            catch { }
            return CreateDefault();
        }

        public void Save(string root)
        {
            try
            {
                var path = GetPath(root);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                using var fs = File.Create(path);
                new DataContractJsonSerializer(typeof(ServerSettings)).WriteObject(fs, this);
            }
            catch { }
        }

        public static string NormalizeHost(string value) => (value ?? "").Trim().ToLowerInvariant();

        public static bool IsValid(ServerSettings? s) =>
            s != null && IsHost(s.host) && s.port >= 1 && s.port <= 65535;

        /// <summary>仅接受 IPv4 / 主机名；不支持 IPv6 字面量与带路径/端口的输入。</summary>
        public static bool IsHost(string? text)
        {
            var value = (text ?? "").Trim();
            if (value.Length == 0 || value.Length > 253) return false;
            if (value.IndexOfAny(new[] { '/', '\\', ':', '?', '#', '@', ' ' }) >= 0) return false;
            var kind = Uri.CheckHostName(value);
            return kind == UriHostNameType.Dns || kind == UriHostNameType.IPv4;
        }

        public static bool TryParsePort(string? text, out int port) =>
            int.TryParse((text ?? "").Trim(), out port) && port >= 1 && port <= 65535;
    }
}
