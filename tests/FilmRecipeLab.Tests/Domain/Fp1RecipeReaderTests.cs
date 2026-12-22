using System.Text;
using FilmRecipeLab.Domain.Models;
using FilmRecipeLab.Infrastructure.Xml;

namespace FilmRecipeLab.Tests.Domain;

public sealed class Fp1RecipeReaderTests
{
    [Fact]
    public void Read_Loads_XT50_Profile_And_Properties()
    {
        const string xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <ConversionProfile application="XRFC" version="1.12.0.0">
              <PropertyGroup device="X-T50" version="X-T50_0100" label="TestRecipe">
                <FilmSimulation>Provia</FilmSimulation>
                <DynamicRange>400</DynamicRange>
                <ExposureBias>0.33</ExposureBias>
                <HDR />
              </PropertyGroup>
            </ConversionProfile>
            """;

        using var source = new MemoryStream(Encoding.UTF8.GetBytes(xml));
        var recipe = new Fp1RecipeReader().Read(source);

        Assert.Equal(XT50Recipe.SupportedDevice, recipe.Device);
        Assert.Equal("X-T50_0100", recipe.ProfileVersion);
        Assert.Equal("TestRecipe", recipe.Label);
        Assert.Equal("Provia", recipe.GetProperty("FilmSimulation"));
        Assert.Equal("400", recipe.GetProperty("DynamicRange"));
        Assert.Equal(string.Empty, recipe.GetProperty("HDR"));
        Assert.Equal("Provia", recipe.FilmSimulation);
        Assert.Equal("400", recipe.DynamicRange);
        Assert.Equal(0.33m, recipe.ExposureBias);
    }

    [Theory]
    [InlineData("", "AUTO")]
    [InlineData("100", "100")]
    [InlineData("200", "200")]
    [InlineData("400", "400")]
    [InlineData("DR100", "100")]
    [InlineData("DR200", "200")]
    [InlineData("DR400", "400")]
    public void Read_Normalizes_Dynamic_Range_For_ComboBox(string xmlValue, string expected)
    {
        var xml = $$"""
            <ConversionProfile>
              <PropertyGroup device="X-T50" version="X-T50_0100" label="TestRecipe">
                <FilmSimulation>Provia</FilmSimulation>
                <DynamicRange>{{xmlValue}}</DynamicRange>
              </PropertyGroup>
            </ConversionProfile>
            """;

        using var source = new MemoryStream(Encoding.UTF8.GetBytes(xml));
        var recipe = new Fp1RecipeReader().Read(source);

        Assert.Equal(expected, recipe.DynamicRange);
    }

    [Fact]
    public void Read_Rejects_Unsupported_Camera()
    {
        const string xml = """
            <ConversionProfile>
              <PropertyGroup device="X-T5" version="X-T5_0100" label="OtherCamera" />
            </ConversionProfile>
            """;

        using var source = new MemoryStream(Encoding.UTF8.GetBytes(xml));

        Assert.Throws<ArgumentException>(() => new Fp1RecipeReader().Read(source));
    }

      [Fact]
      public void Read_Loads_Reference_Profile()
      {
        using var source = new MemoryStream(Encoding.UTF8.GetBytes(CreateReferenceProfileXml()));
        var recipe = new Fp1RecipeReader().Read(source);

        Assert.Equal("X-T50", recipe.Device);
        Assert.Equal("ReferenceProfile", recipe.Label);
        Assert.Equal("Provia", recipe.FilmSimulation);
        Assert.Equal("400", recipe.DynamicRange);
        Assert.Equal(0, recipe.ExposureBias);
        Assert.Equal(0, recipe.HighlightTone);
        Assert.Equal(0, recipe.ShadowTone);
        Assert.Equal(0, recipe.Color);
        Assert.Equal(0, recipe.Sharpness);
        Assert.Equal(0, recipe.NoiseReduction);
        Assert.Equal(0, recipe.Clarity);
        Assert.Equal("INVALID", recipe.WhiteBalance);
        Assert.Equal("OFF", recipe.GrainEffect);
        Assert.Equal("SMALL", recipe.GrainEffectSize);
        Assert.Equal("sRGB", recipe.ColorSpace);
        Assert.Equal("OFF", recipe.DigitalTeleConverter);
      }

      [Fact]
      public void ReadMany_Loads_Each_Profile_Independently()
      {
        var reader = new Fp1RecipeReader();
        var firstFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.FP1");
        var secondFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.FP1");
        File.WriteAllText(firstFile, CreateReferenceProfileXml());
        File.WriteAllText(secondFile, CreateReferenceProfileXml());

        try
        {
          var recipes = reader.ReadMany(new[] { firstFile, secondFile });

          Assert.Equal(2, recipes.Count);
          Assert.All(recipes, recipe => Assert.Equal("X-T50", recipe.Device));
          Assert.NotSame(recipes[0], recipes[1]);
        }
        finally
        {
          File.Delete(firstFile);
          File.Delete(secondFile);
        }
      }

      [Theory]
      [InlineData("P0P67", 0.67)]
      [InlineData("M2P00", -2)]
      [InlineData("P3P00", 3)]
      public void Read_Decodes_ExposureBias_Code(string code, decimal expected)
      {
        var xml = CreateProfileXml($"<ExposureBias>{code}</ExposureBias>");
        using var source = new MemoryStream(Encoding.UTF8.GetBytes(xml));

        var recipe = new Fp1RecipeReader().Read(source);

        Assert.Equal(expected, recipe.ExposureBias);
      }

      [Fact]
      public void Read_Converts_Color_Temperature_To_Kelvin()
      {
        var xml = CreateProfileXml("<WBColorTemp>9000K</WBColorTemp>");
        using var source = new MemoryStream(Encoding.UTF8.GetBytes(xml));

        var recipe = new Fp1RecipeReader().Read(source);

        Assert.Equal(9000, recipe.WhiteBalanceColorTemperature);
      }

      private static string CreateProfileXml(string property)
      {
        return $"""
          <ConversionProfile>
            <PropertyGroup device="X-T50" version="X-T50_0100" label="TestRecipe">
            <FilmSimulation>Sepia</FilmSimulation>
            <DynamicRange>400</DynamicRange>
            {property}
            <WhiteBalance>Temperature</WhiteBalance>
            <DigitalTeleConv>2</DigitalTeleConv>
            </PropertyGroup>
          </ConversionProfile>
          """;
      }

      private static string CreateReferenceProfileXml()
      {
        return """
          <ConversionProfile application="XRFC" version="1.12.0.0">
            <PropertyGroup device="X-T50" version="X-T50_0100" label="ReferenceProfile">
              <FilmSimulation>Provia</FilmSimulation>
              <DynamicRange>400</DynamicRange>
              <ExposureBias>P0P00</ExposureBias>
              <HighlightTone>0</HighlightTone>
              <ShadowTone>0</ShadowTone>
              <Color>0</Color>
              <Sharpness>0</Sharpness>
              <NoisReduction>0</NoisReduction>
              <Clarity>0</Clarity>
              <WhiteBalance>INVALID</WhiteBalance>
              <GrainEffect>OFF</GrainEffect>
              <GrainEffectSize>SMALL</GrainEffectSize>
              <ColorSpace>sRGB</ColorSpace>
              <DigitalTeleConv>OFF</DigitalTeleConv>
            </PropertyGroup>
          </ConversionProfile>
          """;
      }
}
