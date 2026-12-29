using iSukces.Llm.Bielik;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Schema;
using Newtonsoft.Json.Linq;
using Xunit;
using DomainConversation = iSukces.Llm.Common.Domain.Conversation;

namespace Bielik.Common.Tests;

/// <summary>
///     Testy generatora schematów i serializacji definicji narzędzi.
///     Testy nie wymagają uruchamiania serwera inferencji.
/// </summary>
public class SchemaTests
{
    private class Ingredient
    {
        [System.ComponentModel.Description("Nazwa składnika")]
        [JsonSchemaRequired]
        public string Name { get; set; } = "";

        [System.ComponentModel.Description("Ilość składnika")]
        [JsonSchemaRequired]
        public double Quantity { get; set; }
    }

    private class Recipe
    {
        [System.ComponentModel.Description("Nazwa przepisu")]
        [JsonSchemaRequired]
        public string Name { get; set; } = "";

        [System.ComponentModel.Description("Składniki potrawy")]
        [JsonSchemaRequired]
        public List<Ingredient> Ingredients { get; set; } = [];

        [System.ComponentModel.Description("Poziom trudności")]
        [JsonSchemaRequired]
        public Difficulty Difficulty { get; set; }
    }

    private enum Difficulty
    {
        Easy,
        Medium,
        Hard
    }

    [Fact]
    public void T01_Schema_Should_build_without_references()
    {
        var schema = SimpleJsonSchemaBuilder
            .Create<Recipe>()
            .Include<Ingredient>()
            .Build(JSchemaFeatures.DoNotUseReferences);

        var json = schema.JObject;

        Assert.Equal("object", json["type"]?.ToString());
        Assert.NotNull(json["properties"]);
        Assert.Null(json["definitions"]);

        var ingredients = json["properties"]?["ingredients"];
        Assert.NotNull(ingredients);
        Assert.Null(ingredients!["$ref"]);
        Assert.NotNull(ingredients["items"]);
        Assert.Null(ingredients["items"]!["$ref"]);
    }

    [Fact]
    public void T02_Schema_Should_build_with_references()
    {
        var schema = SimpleJsonSchemaBuilder
            .Create<Recipe>()
            .Include<Ingredient>()
            .Build(JSchemaFeatures.Default);

        var json = schema.JObject;

        Assert.NotNull(json["definitions"]);
        Assert.NotNull(json["properties"]?["ingredients"]?["items"]?["$ref"]);
    }

    [Fact]
    public void T03_Schema_Should_keep_required_properties()
    {
        var schema = SimpleJsonSchemaBuilder
            .Create<Recipe>()
            .Include<Ingredient>()
            .Build(JSchemaFeatures.DoNotUseReferences);

        var required = schema.JObject["required"]?.ToObject<string[]>();

        Assert.NotNull(required);
        Assert.Contains("name", required!);
        Assert.Contains("ingredients", required!);
    }

    [Fact]
    public void T04_ToolDefinition_Should_serialize_simplified_parameters()
    {
        var protocol = new BielikProtocol();

        var tool = new ToolSpec(new ToolName("get_weather"), "Pogoda", new LlmToolParameters
        {
            Type = LlmToolParameterType.Object,
            Properties = new Dictionary<string, LlmToolParameterProperty>
            {
                ["location"] = new()
                {
                    Type        = LlmToolParameterType.String,
                    Description = "Miasto"
                }
            },
            Required = ["location"]
        });

        var conversation = new DomainConversation(new LlmModelId("test-model"), [ConversationMessage.User("Hello")])
        {
            Tools = [tool]
        };

        var json = protocol.Serialize(conversation);

        Assert.Contains("\"name\":\"get_weather\"", json);
        Assert.Contains("\"type\":\"object\"", json);
        Assert.Contains("\"location\"", json);
        Assert.Contains("\"required\":[\"location\"]", json);
    }

    [Fact]
    public void T05_ToolDefinition_Should_serialize_json_schema_parameters()
    {
        var protocol = new BielikProtocol();

        var schema = SimpleJsonSchemaBuilder
            .Create<Recipe>()
            .Include<Ingredient>()
            .Build(JSchemaFeatures.DoNotUseReferences);

        var tool = new ToolSpec(new ToolName("get_recipe"), "Przepis", schema);

        var conversation = new DomainConversation(new LlmModelId("test-model"), [ConversationMessage.User("Hello")])
        {
            Tools = [tool]
        };

        var json = protocol.Serialize(conversation);

        Assert.Contains("\"name\":\"get_recipe\"", json);
        Assert.Contains("\"ingredients\"", json);
        Assert.DoesNotContain("\"$ref\"", json);
    }

    [Fact]
    public void T06_ResponseFormat_Should_serialize_to_json_schema_object()
    {
        var schema = SimpleJsonSchemaBuilder
            .Create<Recipe>()
            .Include<Ingredient>()
            .Build(JSchemaFeatures.DoNotUseReferences);

        var format = new ResponseFormat(schema, true, "recipe_schema");

        var json = ResponseFormatSerializer.ToJsonSchemaObject(format);

        Assert.Equal("json_schema", json["type"]?.ToString());
        Assert.Equal("recipe_schema", json["json_schema"]?["name"]?.ToString());
        Assert.True(json["json_schema"]?["strict"]?.Value<bool>());
        Assert.NotNull(json["json_schema"]?["schema"]);
    }

    [Fact]
    public void T07_ResponseFormat_Should_use_default_schema_name()
    {
        var schema = SimpleJsonSchemaBuilder
            .Create<Recipe>()
            .Build(JSchemaFeatures.DoNotUseReferences);

        var format = new ResponseFormat(schema);

        Assert.Equal(ResponseFormat.DefaultSchemaName, format.Name);
        Assert.Equal(ResponseFormatKind.JsonSchema, format.Kind);
    }

    [Fact]
    public void T08_ResponseFormat_Should_be_serialized_by_lm_studio_adapter()
    {
        var protocol = new BielikProtocol(ServerType.LmStudio);

        var schema = SimpleJsonSchemaBuilder
            .Create<Recipe>()
            .Include<Ingredient>()
            .Build(protocol.GetFeatures());

        var conversation = new DomainConversation(new LlmModelId("test-model"), [ConversationMessage.User("Hello")])
        {
            ResponseFormat = new ResponseFormat(schema)
        };

        var json = protocol.Serialize(conversation);

        Assert.Contains("\"response_format\":", json);
        Assert.Contains("\"type\":\"json_schema\"", json);
        Assert.Contains("\"strict\":true", json);
    }

    [Fact]
    public void T09_Schema_Should_reference_enum_without_type_none()
    {
        var schema = SimpleJsonSchemaBuilder
            .Create<Recipe>()
            .Include<Ingredient>()
            .Build(JSchemaFeatures.Default);

        var difficulty = schema.JObject["properties"]?["difficulty"];

        Assert.NotNull(difficulty);
        Assert.Null(difficulty!["type"]);
        Assert.Equal("#/definitions/Difficulty", difficulty["$ref"]?.ToString());
    }

    [Fact]
    public void T10_Schema_Should_not_emit_type_none_for_referenced_property()
    {
        var schema = SimpleJsonSchemaBuilder
            .Create<Recipe>()
            .Include<Ingredient>()
            .Build(JSchemaFeatures.Default);

        var json = schema.JObject.ToString();

        Assert.DoesNotContain("\"none\"", json);
    }
}
