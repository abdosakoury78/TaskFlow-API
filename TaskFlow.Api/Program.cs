
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Register controllers and configure JSON serialization.
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Serialize enums as strings instead of numbers.
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter());
    });

// Register the password hasher for dependency injection.
// Scoped means one instance is created per HTTP request.
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

// Configure Swagger and add JWT Bearer authentication support.
builder.Services.AddSwaggerGen(options =>
{
    // Define the Bearer authentication scheme in Swagger.
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT token"
    });

    // Add the security requirement so Swagger can use the JWT token.
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecuritySchemeReference("Bearer", document),
            new List<string>()
        }
    });
});

// Register AppDbContext and configure PostgreSQL connection.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")
    ));

// Read the JWT secret key from configuration.
var jwtKey = builder.Configuration["Jwt:Key"];

// Register JWT Bearer authentication.
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Configure how incoming JWT tokens are validated.
        options.TokenValidationParameters = new TokenValidationParameters
        {
            // Verify that the token was signed using our secret key.
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Convert.FromBase64String(jwtKey!)
            ),

            // Reject expired tokens.
            ValidateLifetime = true,

            // Do not allow extra time after token expiration.
            ClockSkew = TimeSpan.Zero,

            // Issuer and audience validation are currently disabled.
            ValidateIssuer = false,
            ValidateAudience = false
        };
    });

// Configure CORS to allow requests from the Angular application.
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngular", policy =>
    {
        policy
            .WithOrigins("http://localhost:4200")
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

// Build the application.
var app = builder.Build();

// Enable Swagger only in the Development environment.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Allow requests from the configured Angular origin.
app.UseCors("AllowAngular");

// Redirect HTTP requests to HTTPS.
app.UseHttpsRedirection();

// Authenticate the request and identify the current user.
app.UseAuthentication();

// Check whether the authenticated user is authorized
// to access the requested endpoint.
app.UseAuthorization();

// Register controller endpoints.
app.MapControllers();

// Start the application.
app.Run();
