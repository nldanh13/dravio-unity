using Dravio.Domain.Core;
using Dravio.Server;
using Dravio.Server.Api;
using Npgsql;

var builder=WebApplication.CreateBuilder(args);
PilotApi.Configure(builder);
// Local-only host by default. Public ingress requires a reviewed HTTPS proxy and operational limits.
builder.WebHost.UseUrls("http://127.0.0.1:5080");
builder.Logging.ClearProviders();
string Required(string name)=>Environment.GetEnvironmentVariable(name) is {Length:>0} value
    ? value:throw new InvalidOperationException("Missing "+name);
var cs=new NpgsqlConnectionStringBuilder(Required("DRAVIO_DB_CONNECTION"));
if(cs.SslMode!=SslMode.VerifyFull||cs.IncludeErrorDetail||cs.PersistSecurityInfo||
    string.IsNullOrWhiteSpace(cs.Username)||cs.Username.StartsWith("postgres",StringComparison.OrdinalIgnoreCase)||
    cs.Username.StartsWith("service_role",StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("Use a dedicated database worker login with verified TLS");
cs.MaxPoolSize=16;cs.Timeout=5;cs.CommandTimeout=15;
var allowed=Required("DRAVIO_PILOT_ALLOWED_UIDS").Split(',',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries)
    .Select(Guid.Parse).Where(x=>x!=Guid.Empty).Distinct().ToArray();
if(allowed.Length==0||allowed.Length>20)throw new InvalidOperationException("Pilot requires 1–20 allowlisted test accounts");
using var dataSource=NpgsqlDataSource.Create(cs.ConnectionString);
using var authHttp=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false})
{Timeout=TimeSpan.FromSeconds(5),MaxResponseContentBufferSize=262144};
var identity=new SupabaseIdentity(authHttp,Required("DRAVIO_SUPABASE_URL"),Required("DRAVIO_SUPABASE_PUBLISHABLE_KEY"));
var core=new ServerCommandCore(new PostgresServerStateStore(()=>dataSource.CreateConnection()),new UtcClock());
var app=builder.Build();
PilotApi.Map(app,core,identity,allowed);
app.Run();

sealed class UtcClock:IClock
{
    public long NowMs()=>DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
}
