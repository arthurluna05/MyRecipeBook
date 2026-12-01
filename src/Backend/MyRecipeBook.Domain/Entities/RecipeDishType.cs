using MyRecipeBook.Domain.Enums;

namespace MyRecipeBook.Domain.Entities;

public class RecipeDishType
{
    public DishType Type { get; set; }

    public Guid RecipeId { get; set; }
}
