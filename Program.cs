// A tiny Byte Pair Encoding (BPE) tokenizer + token counter, exposed as a Web API.
// Same idea that GPT-style tokenizers use, just small and readable.
//
// Run:  dotnet run   -> then open http://localhost:5000/swagger (or use MyConsoleApp.http)

using MyConsoleApp.Api;
using MyConsoleApp.Tokenizer;

var builder = WebApplication.CreateBuilder(args);

// Train the tokenizer once at startup and share it. After training it is only read,
// so it is safe to use from concurrent requests.
builder.Services.AddSingleton(_ =>
{
    var tokenizer = new SimpleBpeTokenizer();
    tokenizer.Train(DefaultCorpus.Load(), vocabSize: 400);
    return tokenizer;
});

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
