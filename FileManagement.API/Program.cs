using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Identity.Web;
using Microsoft.OpenApi;


var builder = WebApplication.CreateBuilder(args);

var configuration = builder.Configuration;

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddInfrastructure(configuration, builder.Environment);
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Azure File Management API",
        Version = "v1"
    });

    options.AddSecurityDefinition("oauth2", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.OAuth2,

        Flows = new OpenApiOAuthFlows
        {
            AuthorizationCode = new OpenApiOAuthFlow
            {
                AuthorizationUrl = new Uri(
                    $"https://login.microsoftonline.com/{builder.Configuration["AzureAd:TenantId"]}/oauth2/v2.0/authorize"),

                TokenUrl = new Uri(
                    $"https://login.microsoftonline.com/{builder.Configuration["AzureAd:TenantId"]}/oauth2/v2.0/token"),

                Scopes = new Dictionary<string, string>
                {
                    {
                        $"api://{builder.Configuration["AzureAd:ClientId"]}/Files.ReadWrite",
                        "Access File Management API"
                    }
                }
            }
        }
    });

    options.AddSecurityRequirement(document =>
        new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecuritySchemeReference(
                    "oauth2",
                    document),
                new List<string>
                {
                    $"api://{builder.Configuration["AzureAd:ClientId"]}/Files.ReadWrite"
                }
            }
        });
});
builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularClient", policy =>
    {
        policy
            .WithOrigins("http://localhost:4200")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var tenantId = builder.Configuration["AzureAd:TenantId"];
var clientId = builder.Configuration["AzureAd:ClientId"];
if(!string.IsNullOrEmpty(tenantId) && !string.IsNullOrEmpty(clientId))
{
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddMicrosoftIdentityWebApi(configuration.GetSection("AzureAd"));


}
builder.Services.AddAuthorization();
var app = builder.Build();


if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/swagger/v1/swagger.json",
            "Azure File Management API v1");

        options.OAuthClientId(
            builder.Configuration["AzureAd:SwaggerClientId"]);

        options.OAuthUsePkce();

        options.OAuthScopes(
            $"api://{builder.Configuration["AzureAd:ClientId"]}/Files.ReadWrite");
    });
}

app.UseHttpsRedirection();
app.UseCors("AngularClient");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapGet("/health", () =>
    Results.Ok(new
    {
        Status = "Healthy",
        Application = "Azure File Management API",
        Version = "1.0"
    }))
    .AllowAnonymous();

app.Run();
