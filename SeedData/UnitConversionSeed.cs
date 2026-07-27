using IMS.Data;
using IMS.Models;

namespace IMS.SeedData
{
    public static class UnitConversionSeed
    {
        public static async Task SeedUnitConversionsAsync(ApplicationDbContext context)
        {
            if (context.UnitConversions.Any())
                return;

            var units = new List<UnitConversion>
            {
                new UnitConversion
                {
                    UnitName = "Kilogram",
                    UnitSymbol = "kg",
                    ConversionToKg = 1,
                    CanBuy = true,
                    CanSell = true,
                    Description = "Base unit for weight measurement",
                    IsActive = true,
                    CreatedDate = DateTime.UtcNow
                },
                new UnitConversion
                {
                    UnitName = "Ton",
                    UnitSymbol = "ton",
                    ConversionToKg = 1000,
                    CanBuy = true,
                    CanSell = false,
                    Description = "1000 kilograms",
                    IsActive = true,
                    CreatedDate = DateTime.UtcNow
                },
                new UnitConversion
                {
                    UnitName = "25kg Sack",
                    UnitSymbol = "sack25",
                    ConversionToKg = 25,
                    CanBuy = false,
                    CanSell = true,
                    Description = "Standard 25kg sack",
                    IsActive = true,
                    CreatedDate = DateTime.UtcNow
                },
                new UnitConversion
                {
                    UnitName = "50kg Sack",
                    UnitSymbol = "sack50",
                    ConversionToKg = 50,
                    CanBuy = false,
                    CanSell = true,
                    Description = "Standard 50kg sack",
                    IsActive = true,
                    CreatedDate = DateTime.UtcNow
                }
            };

            context.UnitConversions.AddRange(units);
            await context.SaveChangesAsync();
        }
    }
}