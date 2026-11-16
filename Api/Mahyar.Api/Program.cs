using Mahyar.Api.Endpoints;
using Mahyar.Api.ErrorHandling;
using Mahyar.Application.Common;
using Mahyar.Application.Identity.Uc01RegisterUser;
using Mahyar.Application.QuranContent;
using Mahyar.Application.QuranContent.Uc05BrowseSurahs;
using Mahyar.Application.QuranContent.Uc06OpenSurah;
using Mahyar.Application.QuranContent.Uc07OpenVerse;
using Mahyar.Infrastructure;
using Mahyar.Persistence;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Mahyar")
    ?? throw new InvalidOperationException("Connection string 'Mahyar' is missing.");

builder.Services.AddMahyarPersistence(connectionString);
builder.Services.AddMahyarInfrastructure(connectionString);
builder.Services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
builder.Services.AddScoped<ICommandHandler<Uc01RegisterUserCommand, Uc01RegisterUserResult>, Uc01RegisterUserHandler>();
builder.Services.AddScoped<IQueryHandler<Uc05BrowseSurahsQuery, Uc05BrowseSurahsResult>, Uc05BrowseSurahsHandler>();
builder.Services.AddScoped<IQueryHandler<Uc06OpenSurahQuery, SurahDetailDto>, Uc06OpenSurahHandler>();
builder.Services.AddScoped<IQueryHandler<Uc07OpenVerseQuery, VerseDetailDto>, Uc07OpenVerseHandler>();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ProblemDetailsExceptionHandler>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseExceptionHandler();
app.MapIdentityEndpoints();
app.MapQuranEndpoints();

app.Run();

// Makes the entry point visible to integration tests.
public partial class Program { }
