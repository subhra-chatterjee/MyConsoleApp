// A token counter exposed as a Web API, using the real GPT-4o tokenizer (o200k_base).
// Tokenizer/SimpleBpeTokenizer.cs is a small, readable BPE version kept for learning; it is not used here.
//
// Run:  dotnet run   -> then open http://localhost:5000/swagger (or use MyConsoleApp.http)

using Microsoft.ML.Tokenizers;
using MyConsoleApp.Api;

var builder = WebApplication.CreateBuilder(args);

// Load the tokenizer once at startup and share it between requests.
// The vocabulary ships in a NuGet package, so nothing is downloaded at runtime.
builder.Services.AddSingleton(TiktokenTokenizer.CreateForEncoding(TokenizerEndpoints.EncodingName));

// CORS: let the Angular front end (token-calculator) call this API from the browser.
// Origins come from "Cors:AllowedOrigins" in appsettings.json.
const string FrontendCors = "frontend";
string[] allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                          ?? ["http://localhost:4200"];
builder.Services.AddCors(options =>
    options.AddPolicy(FrontendCors, policy =>
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

// Swagger: OpenAPI document + interactive UI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();    // /swagger/v1/swagger.json
    app.UseSwaggerUI();  // /swagger
}

app.UseCors(FrontendCors);

app.MapTokenizerEndpoints();

app.Run();
