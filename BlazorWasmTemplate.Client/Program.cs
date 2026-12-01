using Blazored.LocalStorage;
using BlazorWasmTemplate.Client;
using BlazorWasmTemplate.Client.Handler;
using BlazorWasmTemplate.Client.Provider;
using BlazorWasmTemplate.Client.Services.Auth;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddMudServices();

builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthenticationStateDeserialization();
builder.Services.AddLocalization();
builder.Services.AddBlazoredLocalStorage();

builder.Services.AddSingleton<JwtAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<JwtAuthStateProvider>());
builder.Services.AddScoped<AuthHeaderHandler>();
builder.Services.AddScoped<RetryOnUnauthorizedHandler>();

builder.Services.AddHttpClient<IAuthService, AuthService>(o => { o.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress); })
    .AddHttpMessageHandler<RetryOnUnauthorizedHandler>()
    .AddHttpMessageHandler<AuthHeaderHandler>().RemoveAllLoggers();
builder.Services.AddHttpClient("RefreshClient", o => { o.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress); }).RemoveAllLoggers();

var host = builder.Build();
await host.SetDefaultCulture();
await host.RunAsync();
