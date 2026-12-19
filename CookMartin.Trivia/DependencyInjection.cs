using CookMartin.Trivia.Services;
using CookMartin.Trivia.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace CookMartin.Trivia;

public static class DependencyInjection
{
    public static IServiceCollection AddTriviaServices(this IServiceCollection services)
    {
        services.AddScoped<ITriviaService, TriviaService>();
        return services;
    }
}
