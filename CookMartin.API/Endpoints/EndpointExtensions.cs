using CookMartin.API.Endpoints.Budget;
using CookMartin.API.Endpoints.NoteCard;
using CookMartin.API.Endpoints.Oscar;
using CookMartin.API.Endpoints.Trivia;

namespace CookMartin.API.Endpoints;

public static class EndpointExtensions
{
    public static void MapAllEndpoints(this WebApplication app)
    {
        app.MapBlobEndpoints();
        app.MapCollectionEndpoints();
        app.MapNotecardEndpoints();
        app.MapQuizEndpoints();
        app.MapOscarEndpoints();
        app.MapTriviaEndpoints();
        app.MapBudgetCollectionEndpoints();
        app.MapBudgetEndpoints();
        app.MapBudgetItemEndpoints();
        app.MapRecurringItemEndpoints();
    }
}
