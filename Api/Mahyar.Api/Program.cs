using Mahyar.Api.Endpoints;
using Mahyar.Api.ErrorHandling;
using Mahyar.Application.Common;
using Mahyar.Application.Identity.Uc01RegisterUser;
using Mahyar.Infrastructure;
using Mahyar.Persistence;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Mahyar")
    ?? throw new InvalidOperationException("Connection string 'Mahyar' is missing.");

builder.Services.AddMahyarPersistence(connectionString);
builder.Services.AddMahyarInfrastructure(connectionString);
builder.Services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
builder.Services.AddScoped<ICommandHandler<Uc01RegisterUserCommand, Uc01RegisterUserResult>, Uc01RegisterUserHandler>();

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

app.Run();

// Makes the entry point visible to integration tests.
public partial class Program { }
