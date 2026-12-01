using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace Dravio.Server.Api;

public enum IdentityStatus { Verified, Denied, Unavailable }
public readonly record struct IdentityResult(IdentityStatus Status,Guid Account);
public interface IPilotIdentity
{
    Task<IdentityResult> Verify(string token,CancellationToken cancellation);
}

// Verify on the project's actual Auth server, not by decoding an unverified JWT.
// No token, email, upstream response or exception details are returned to the caller.
public sealed class SupabaseIdentity : IPilotIdentity
{
    readonly HttpClient http;
    readonly Uri endpoint;
    readonly string key;
    public SupabaseIdentity(HttpClient http,string projectUrl,string publishableKey)
    {
        this.http=http??throw new ArgumentNullException(nameof(http));
        if(!Uri.TryCreate(projectUrl,UriKind.Absolute,out var origin)||origin.Scheme!="https"||
            origin.AbsolutePath!="/"||origin.UserInfo!=""||origin.Query!=""||origin.Fragment!=""||
            !origin.Host.EndsWith(".supabase.co",StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Expected a Supabase HTTPS project origin");
        if(string.IsNullOrWhiteSpace(publishableKey)||!publishableKey.StartsWith("sb_publishable_",StringComparison.Ordinal)||
            publishableKey.Any(char.IsWhiteSpace))throw new ArgumentException("Expected a publishable key");
        endpoint=new Uri(origin,"/auth/v1/user");key=publishableKey;
    }
    public async Task<IdentityResult> Verify(string token,CancellationToken cancellation)
    {
        if(string.IsNullOrWhiteSpace(token)||token.Length>8192||token.Any(char.IsWhiteSpace))
            return new(IdentityStatus.Denied,Guid.Empty);
        using var request=new HttpRequestMessage(HttpMethod.Get,endpoint);
        request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",token);
        request.Headers.Add("apikey",key);
        try
        {
            using var response=await http.SendAsync(request,HttpCompletionOption.ResponseContentRead,cancellation);
            if(response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.BadRequest)
                return new(IdentityStatus.Denied,Guid.Empty);
            if(!response.IsSuccessStatusCode)return new(IdentityStatus.Unavailable,Guid.Empty);
            using var json=JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellation));
            var u=json.RootElement;
            if(u.ValueKind!=JsonValueKind.Object||!u.TryGetProperty("id",out var id)||
                id.ValueKind!=JsonValueKind.String||!Guid.TryParse(id.GetString(),out var account)||account==Guid.Empty||
                !u.TryGetProperty("role",out var role)||role.ValueKind!=JsonValueKind.String||role.GetString()!="authenticated"||
                !u.TryGetProperty("email_confirmed_at",out var confirmed)||confirmed.ValueKind!=JsonValueKind.String||
                !DateTimeOffset.TryParse(confirmed.GetString(),out _)||
                (u.TryGetProperty("is_anonymous",out var anon)&&anon.ValueKind!=JsonValueKind.False))
                return new(IdentityStatus.Denied,Guid.Empty);
            return new(IdentityStatus.Verified,account);
        }
        catch(HttpRequestException){return new(IdentityStatus.Unavailable,Guid.Empty);}
        catch(JsonException){return new(IdentityStatus.Unavailable,Guid.Empty);}
        catch(TaskCanceledException) when(!cancellation.IsCancellationRequested){return new(IdentityStatus.Unavailable,Guid.Empty);}
    }
}
