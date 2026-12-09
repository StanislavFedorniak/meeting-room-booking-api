using MeetingRoomBooking.Api.Bookings;
using MeetingRoomBooking.Api.Errors;
using MeetingRoomBooking.Api.Json;
using MeetingRoomBooking.Api.OpenApi;
using MeetingRoomBooking.Api.Security;
using MeetingRoomBooking.Data;
using MeetingRoomBooking.Data.Seeding;
using MeetingRoomBooking.Integrations;
using MeetingRoomBooking.Services;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers(options =>
    {
        options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider());

        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    })
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new StrictDateTimeOffsetConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddOpenApi(options => options
    .AddDocumentTransformer<BearerSecurityTransformer>()
    .AddOperationTransformer<BearerSecurityTransformer>());
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
    .AllowAnyHeader()
    .AllowAnyMethod()));
builder.Services.AddServices(builder.Configuration);
builder.Services.AddData(builder.Configuration);
builder.Services.AddIntegrations(builder.Configuration);
builder.Services.AddHostedService<BookingExpiryWorker>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();

if (app.Environment.IsDevelopment())
{
    await app.Services.MigrateDatabaseAsync(app.Lifetime.ApplicationStopping);
    await app.Services.SeedDevelopmentUsersAsync(app.Lifetime.ApplicationStopping);
    app.MapOpenApi().AllowAnonymous();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "v1"));
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

await app.RunAsync();
