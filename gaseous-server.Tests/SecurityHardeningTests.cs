using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;
using gaseous_server;
using gaseous_server.Classes;
using gaseous_server.Classes.Configuration.Models.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Xunit;

namespace gaseous_server.Tests;

public class SecurityHardeningTests
{
    [Theory]
    [InlineData("image.svg", "<svg></svg>")]
    [InlineData("image.png", "<svg></svg>")]
    [InlineData("image.jpg", "<svg></svg>")]
    public void ProfileImages_RejectSvgEvenWhenRenamed(string filename, string content)
    {
        Assert.False(UserProfile.IsSupportedImage(filename, System.Text.Encoding.UTF8.GetBytes(content)));
    }

    [Fact]
    public void ProfileImages_AcceptSupportedImageSignatures()
    {
        Assert.True(UserProfile.IsSupportedImage("avatar.PNG", new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }));
        Assert.True(UserProfile.IsSupportedImage("avatar.jpeg", new byte[] { 255, 216, 255 }));
        Assert.True(UserProfile.IsSupportedImage("avatar.gif", "GIF89a"u8.ToArray()));
        Assert.True(UserProfile.IsSupportedImage("avatar.bmp", "BM"u8.ToArray()));
    }

    [Theory]
    [InlineData("..", "game")]
    [InlineData("platform", "../outside")]
    [InlineData("platform", "/absolute")]
    [InlineData("platform", "nested\\outside")]
    public void RomPath_RejectsUnsafeComponents(string platform, string game)
    {
        Assert.Throws<InvalidOperationException>(() =>
            ImportGame.GetContainedRomPath(Path.GetTempPath(), platform, game, "game.rom"));
    }

    [Fact]
    public void RomPath_StaysWithinLibrary()
    {
        string root = Path.Combine(Path.GetTempPath(), "library");
        Assert.Equal(Path.Combine(root, "Platform", "Game", "game.rom"),
            ImportGame.GetContainedRomPath(root, "Platform", "Game", "game.rom"));
    }

    [Fact]
    public void RomPath_RejectsExistingSymlink()
    {
        if (OperatingSystem.IsWindows()) return;
        string root = Path.Combine(Path.GetTempPath(), "gaseous-path-test-" + Guid.NewGuid());
        Directory.CreateDirectory(root);
        try
        {
            Directory.CreateSymbolicLink(Path.Combine(root, "Platform"), Path.GetTempPath());
            Assert.Throws<InvalidOperationException>(() =>
                ImportGame.GetContainedRomPath(root, "Platform", "Game", "game.rom"));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public void HttpsSettings_LoadsPemAndPfxCertificates()
    {
        string directory = Path.Combine(Path.GetTempPath(), "gaseous-cert-test-" + Guid.NewGuid());
        Directory.CreateDirectory(directory);
        try
        {
            using RSA key = RSA.Create(2048);
            var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            using X509Certificate2 certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-1), DateTimeOffset.UtcNow.AddDays(1));
            string pem = Path.Combine(directory, "certificate.pem");
            string keyPath = Path.Combine(directory, "key.pem");
            string pfx = Path.Combine(directory, "certificate.pfx");
            File.WriteAllText(pem, certificate.ExportCertificatePem());
            File.WriteAllText(keyPath, key.ExportPkcs8PrivateKeyPem());
            File.WriteAllBytes(pfx, certificate.Export(X509ContentType.Pfx, "test-password"));

            var pemCertificate = new HttpsSettings { CertificatePath = pem, PrivateKeyPath = keyPath }.LoadCertificate();
            var pfxCertificate = new HttpsSettings { CertificatePath = pfx, CertificatePassword = "test-password" }.LoadCertificate();
            Assert.True(pemCertificate.Certificate.HasPrivateKey);
            Assert.True(pfxCertificate.Certificate.HasPrivateKey);
            Assert.Equal(certificate.Thumbprint, pemCertificate.Certificate.Thumbprint);
            Assert.Equal(certificate.Thumbprint, pfxCertificate.Certificate.Thumbprint);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public void HttpsSettings_RejectsMissingCertificate()
    {
        Assert.Throws<InvalidOperationException>(() => new HttpsSettings().LoadCertificate());
    }

    [Fact]
    public void HttpsConfiguration_BindsFromConfigFile()
    {
        // HTTPS is configured through the shared config system (configuration.json),
        // deserialized into ConfigFile with the same settings Config uses
        // (NullValueHandling.Ignore + MissingMemberHandling.Ignore). This mirrors how
        // Program.cs reads Config.HttpsConfiguration.
        string json = """
        {
            "HttpsConfiguration": {
                "Port": 6000,
                "CertificatePath": "/certs/certificate.pem",
                "PrivateKeyPath": "/certs/key.pem",
                "CertificatePassword": "secret",
                "RedirectHttp": true
            }
        }
        """;
        var serializerSettings = new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore,
            MissingMemberHandling = MissingMemberHandling.Ignore
        };
        var config = JsonConvert.DeserializeObject<ConfigFile>(json, serializerSettings);

        var httpsSettings = config!.HttpsConfiguration;
        Assert.Equal(6000, httpsSettings.Port);
        Assert.Equal("/certs/certificate.pem", httpsSettings.CertificatePath);
        Assert.Equal("/certs/key.pem", httpsSettings.PrivateKeyPath);
        Assert.Equal("secret", httpsSettings.CertificatePassword);
        Assert.True(httpsSettings.RedirectHttp);
        Assert.True(httpsSettings.Enabled); // PEM certificate + private key path
    }

    [Fact]
    public void ConfigFile_KeepsHttpsDefaultsWhenSectionMissing()
    {
        // Existing config files have no HttpsConfiguration section; deserialization must
        // keep the default instance (port 5199, not configured -> HTTP-only) rather
        // than nulling the section. This keeps the change backward-compatible.
        var serializerSettings = new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore,
            MissingMemberHandling = MissingMemberHandling.Ignore
        };
        var config = JsonConvert.DeserializeObject<ConfigFile>("{}", serializerSettings);

        Assert.NotNull(config!.HttpsConfiguration);
        Assert.Equal(5199, config.HttpsConfiguration.Port);
        Assert.False(config.HttpsConfiguration.Enabled); // no certificate configured
    }

    [Fact]
    public async Task HttpsSettings_ServesRequestsWithConfiguredCertificate()
    {
        string directory = Path.Combine(Path.GetTempPath(), "gaseous-tls-test-" + Guid.NewGuid());
        Directory.CreateDirectory(directory);
        try
        {
            using RSA key = RSA.Create(2048);
            var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            using X509Certificate2 certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-1), DateTimeOffset.UtcNow.AddDays(1));
            string pfx = Path.Combine(directory, "certificate.pfx");
            File.WriteAllBytes(pfx, certificate.Export(X509ContentType.Pfx, "test-password"));
            var loaded = new HttpsSettings { CertificatePath = pfx, CertificatePassword = "test-password" }.LoadCertificate();

            var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions
            {
                ContentRootPath = directory,
                EnvironmentName = "Development"
            });
            builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0,
                listen => listen.UseHttps(https =>
                {
                    https.ServerCertificate = loaded.Certificate;
                    https.ServerCertificateChain = loaded.Chain;
                })));
            await using var app = builder.Build();
            app.MapGet("/", () => "ok");
            await app.StartAsync();
            var addresses = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!;
            var handler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = (_, peer, _, _) => peer?.Thumbprint == certificate.Thumbprint
            };
            using var client = new HttpClient(handler);
            Assert.Equal("ok", await client.GetStringAsync(Assert.Single(addresses.Addresses)));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task PasswordLoginRateLimit_RejectsTwentyFirstAttemptPerIp()
    {
        string directory = Path.Combine(Path.GetTempPath(), "gaseous-rate-test-" + Guid.NewGuid());
        Directory.CreateDirectory(directory);
        try
        {
            var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions
            {
                ContentRootPath = directory,
                EnvironmentName = "Development"
            });
            builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0));
            builder.Services.AddRateLimiter(LoginRateLimit.Configure);
            await using var app = builder.Build();
            app.Use(async (context, next) =>
            {
                if (context.Request.Headers.TryGetValue("Test-Remote-Ip", out var ip))
                    context.Connection.RemoteIpAddress = IPAddress.Parse(ip.ToString());
                await next(context);
            });
            app.UseRouting();
            app.UseRateLimiter();
            app.MapPost("/", () => "ok").RequireRateLimiting(LoginRateLimit.PolicyName);
            await app.StartAsync();
            var addresses = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!;
            using var client = new HttpClient { BaseAddress = new Uri(Assert.Single(addresses.Addresses)) };
            for (int i = 0; i < 20; i++)
            {
                using var response = await client.PostAsync("/", null);
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            }
            using var blocked = await client.PostAsync("/", null);
            Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
            using var otherRequest = new HttpRequestMessage(HttpMethod.Post, "/");
            otherRequest.Headers.Add("Test-Remote-Ip", "192.0.2.1");
            using var otherIp = await client.SendAsync(otherRequest);
            Assert.Equal(HttpStatusCode.OK, otherIp.StatusCode);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Theory]
    // Untrusted remote: forwarded headers are never applied.
    [InlineData("192.0.2.10", false, true, "192.0.2.10")]
    // Trusted remote, untrusted header entry, RequireHeaderSymmetry (new default true): ignored.
    [InlineData("192.0.2.10", true, true, "192.0.2.10")]
    [InlineData("127.0.0.1", false, true, "127.0.0.1")]
    // Symmetry explicitly disabled: untrusted header entries are applied (legacy behaviour).
    [InlineData("192.0.2.10", true, false, "198.51.100.4")]
    [InlineData("127.0.0.1", false, false, "198.51.100.4")]
    public async Task ForwardedHeaders_OnlyTrustKnownProxies(string remote, bool configureProxy, bool requireSymmetry, string expected)
    {
        var proxy = new ReverseProxy();
        proxy.RequireHeaderSymmetry = requireSymmetry;
        if (configureProxy) proxy.KnownProxies.Add(remote);
        var options = new ForwardedHeadersOptions();
        ForwardedProxy.Configure(options, proxy);
        var middleware = new ForwardedHeadersMiddleware(_ => Task.CompletedTask,
            NullLoggerFactory.Instance, Options.Create(options));
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(remote);
        context.Request.Headers["X-Forwarded-For"] = "198.51.100.4";
        await middleware.Invoke(context);
        Assert.Equal(IPAddress.Parse(expected), context.Connection.RemoteIpAddress);
    }

    [Fact]
    public async Task ForwardedHeaders_WildcardTrustedEntriesRejected()
    {
        var proxy = new ReverseProxy();
        proxy.KnownProxies.Add("0.0.0.0");
        proxy.KnownProxies.Add("::");
        proxy.KnownNetworks.Add("0.0.0.0/0");
        proxy.KnownNetworks.Add("::/0");
        var options = new ForwardedHeadersOptions();
        // Drop the default loopback trust entries so the assertions isolate the
        // explicitly configured wildcards.
        options.KnownProxies.Clear();
        options.KnownNetworks.Clear();
        ForwardedProxy.Configure(options, proxy);
        // Wildcard entries are refused rather than trusted.
        Assert.Empty(options.KnownProxies);
        Assert.Empty(options.KnownNetworks);

        // With the wildcards refused, an untrusted remote cannot have its
        // X-Forwarded-For honoured.
        var middleware = new ForwardedHeadersMiddleware(_ => Task.CompletedTask,
            NullLoggerFactory.Instance, Options.Create(options));
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse("192.0.2.10");
        context.Request.Headers["X-Forwarded-For"] = "198.51.100.4";
        await middleware.Invoke(context);
        Assert.Equal(IPAddress.Parse("192.0.2.10"), context.Connection.RemoteIpAddress);
    }
}
