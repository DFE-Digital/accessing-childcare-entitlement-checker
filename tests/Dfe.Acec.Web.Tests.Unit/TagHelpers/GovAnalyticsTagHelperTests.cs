using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Dfe.Acec.Web.TagHelpers;
using Dfe.Acec.Web.TagHelpers.GovAnalytics;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Dfe.Acec.Web.Tests.Unit.TagHelpers;

[SuppressMessage("Naming", "CA1707:Identifiers should not contain underscores")]
public class GovAnalyticsTagHelperTests
{
    private static (TagHelperContext context, TagHelperOutput output) CreateTagHelperContextAndOutput(
        string tagName,
        TagHelperAttributeList attributes,
        string innerText = "Default Button Text")
    {
        var context = new TagHelperContext(
            attributes,
            new Dictionary<object, object>(),
            Guid.NewGuid().ToString("N"));

        var tagHelperContent = new DefaultTagHelperContent();
        tagHelperContent.SetContent(innerText);

        var output = new TagHelperOutput(
            tagName,
            attributes,
            getChildContentAsync: (_, _) => Task.FromResult<TagHelperContent>(tagHelperContent));

        return (context, output);
    }

    [Fact]
    public async Task SelectContentTagHelper_ThrowsException_WhenRequiredAttributesAreMissing()
    {
        // Arrange
        var tagHelper = new GovSelectContentTagHelper
        {
            ToolName = "childcare_eligibility_checker",
            Section = "children details"
            // Action and UiText deliberately omitted
        };

        var attributes = new TagHelperAttributeList
        {
            { "govg4-select-content", null },
            { "govg4-tool-name", "childcare_eligibility_checker" },
            { "govg4-section", "children details" }
        };

        var (context, output) = CreateTagHelperContextAndOutput("button", attributes);

        // Act
        var exception = await Assert.ThrowsAsync<GovTagHelperBase.GovAnalyticsMissingParameterException>(() => tagHelper.ProcessAsync(context, output));

        // Assert (the keywords)
        Assert.Contains("requires", exception.Message);
        Assert.Contains("govg4-ui-text", exception.Message);
        Assert.Contains("govg4-action", exception.Message);
    }

    [Fact]
    public async Task GovNavigationTagHelper_ThrowsException_WhenRequiredAttributesAreMissing()
    {
        // Arrange
        var tagHelper = new GovNavigationTagHelper
        {
            ToolName = "childcare_eligibility_checker",
            Section = "children details"
            // Action and UiText deliberately omitted
        };

        var attributes = new TagHelperAttributeList
        {
            { "govg4-navigation", null },
            { "govg4-tool-name", "childcare_eligibility_checker" },
            { "govg4-section", "children details" }
        };

        var (context, output) = CreateTagHelperContextAndOutput("button", attributes);

        // Act
        var exception = await Assert.ThrowsAsync<GovTagHelperBase.GovAnalyticsMissingParameterException>(() => tagHelper.ProcessAsync(context, output));

        // Assert (the keywords)
        Assert.Contains("requires", exception.Message);
        Assert.Contains("govg4-ui-text", exception.Message);
        Assert.Contains("govg4-action", exception.Message);
    }

    private static (GovTagHelperBase concrete, TagHelperAttributeList inputAttributes, Dictionary<string, object> expectedProperties)
        GetExpectedAttributes(Type type)
    {
        if (Activator.CreateInstance(type) is not GovTagHelperBase expectedModel)
        {
            throw new ArgumentException($"Unsupported TagHelper type: {type.Name}, unable to cast to GovTagHelperBase");
        }
        // base model defaults
        expectedModel.ToolName = "checker";
        expectedModel.Section = "details";
        expectedModel.UiText = "Some Ui Text";
        expectedModel.MetricName = "count";
        expectedModel.MetricValue = 2;

        string? expectedEventName;
        string? markerAttributeName;

        // Type-specific model, markers, names
        switch (expectedModel)
        {
            case GovSelectContentTagHelper select:
                select.Action = "add_child";
                select.Type = "button";
                expectedEventName = "select_content";
                markerAttributeName = "govg4-select-content";
                break;

            case GovImpressionTagHelper impression:
                impression.Action = "impression";
                impression.Type = "heading";
                expectedEventName = "view_item_list";
                markerAttributeName = "govg4-impression";
                break;

            case GovNavigationTagHelper navigation:
                navigation.Action = "navigation";
                navigation.Type = "a";
                expectedEventName = "navigation";
                markerAttributeName = "govg4-navigation";
                break;


            default:
                throw new ArgumentException($"Unsupported TagHelper type: {type.Name}");
        }

        //base attributes and expected properties
        var inputAttributes = new TagHelperAttributeList
        {
            { markerAttributeName, null },
            { "govg4-tool-name", expectedModel.ToolName },
            { "govg4-section", expectedModel.Section },
            { "govg4-action", expectedModel.Action },
            { "govg4-ui-text", expectedModel.UiText },
            { "govg4-metric-name", expectedModel.MetricName },
            { "govg4-metric-value", expectedModel.MetricValue }
        };


        var expectedPropertyMap = new Dictionary<string, object>
        {
            { "event", "gov_event" },
            { "event_name", expectedEventName },
            { "tool_name", expectedModel.ToolName },
            { "section", expectedModel.Section },
            { "action", expectedModel.Action },
            { "ui_text", expectedModel.UiText },
            { "metric_name", expectedModel.MetricName },
            { "metric_value", expectedModel.MetricValue }
        };

        return (expectedModel, inputAttributes, expectedPropertyMap);
    }

    private static void AssertJsonValue<T>(T expectedValue, JsonElement propertyElement, string propertyName)
    {
        switch (expectedValue)
        {
            case string expectedString:
                Assert.Equal(JsonValueKind.String, propertyElement.ValueKind);
                Assert.Equal(expectedString, propertyElement.GetString());
                break;

            case int expectedInt:
                Assert.Equal(JsonValueKind.Number, propertyElement.ValueKind);
                Assert.Equal(expectedInt, propertyElement.GetInt32());
                break;

            default:
                Assert.Fail($"Unsupported expected value type '{expectedValue?.GetType().Name}' for property '{propertyName}'.");
                break;
        }
    }

    [Theory]
    [InlineData(typeof(GovSelectContentTagHelper))]
    [InlineData(typeof(GovImpressionTagHelper))]
    [InlineData(typeof(GovNavigationTagHelper))]
    public async Task TagHelperSerializesCorrectDataGovEventAndCleansUpAttributes(Type type)
    {
        // Arrange
        var (concrete, inputAttributes, expectedPropertyMap) = GetExpectedAttributes(type);
        var expectedRemovedTags = new TagHelperAttributeList(inputAttributes);
        var (context, output) = CreateTagHelperContextAndOutput("button", inputAttributes);

        // Act
        await concrete.ProcessAsync(context, output);

        // Assert
        // verify data-govg4-event payload structure
        var jsonAttribute = output.Attributes["data-govg4-event"];
        Assert.NotNull(jsonAttribute);

        using var jsonDoc = JsonDocument.Parse(jsonAttribute.Value.ToString()!);
        var jsonModel = jsonDoc.RootElement;

        foreach (var (propertyName, expectedValue) in expectedPropertyMap)
        {
            Assert.True(
                jsonModel.TryGetProperty(propertyName, out var propertyElement),
                $"JSON payload on {type.Name} is missing the expected property '{propertyName}'."
            );

            AssertJsonValue(expectedValue, propertyElement, propertyName);
        }

        // verify govg4-* attributes were stripped
        foreach (var attr in expectedRemovedTags)
        {
            var attributeName = attr.Name;
            var actualAttribute = output.Attributes[attributeName];

            Assert.True(
                actualAttribute is null,
                $"Expected temporary attribute '{attributeName}' to be stripped from output, but it was retained."
            );
        }
    }

    [Fact]
    public async Task Process_OmittedUiText_FallsBackToInnerHtml()
    {
        // Arrange: UiText is intentionally left null
        var tagHelper = new GovSelectContentTagHelper
        {
            ToolName = "childcare_eligibility_checker",
            Section = "applicant_details",
            Action = "continue"
        };

        var inputAttributes = new TagHelperAttributeList
        {
            { "govg4-select-content", null },
            { "govg4-tool-name", tagHelper.ToolName },
            { "govg4-section", tagHelper.Section },
            { "govg4-action", tagHelper.Action }
        };

        const string expectedButtonText = "Save and continue";
        var (context, output) = CreateTagHelperContextAndOutput(
            "button",
            inputAttributes,
            innerText: expectedButtonText
        );

        // Act
        await tagHelper.ProcessAsync(context, output);

        // Assert
        var jsonAttr = output.Attributes["data-govg4-event"]?.Value?.ToString();
        Assert.True(
            jsonAttr is not null,
            "Expected 'data-govg4-event' attribute to be emitted."
        );

        using var doc = JsonDocument.Parse(jsonAttr);
        var actualUiText = doc.RootElement.GetProperty("ui_text").GetString();

        Assert.True(
            expectedButtonText == actualUiText,
            $"ui_text fallback mismatch. Expected '{expectedButtonText}', but found '{actualUiText}'."
        );
    }

    [Theory]
    [InlineData(typeof(GovSelectContentTagHelper))]
    [InlineData(typeof(GovImpressionTagHelper))]
    [InlineData(typeof(GovNavigationTagHelper))]
    public async Task TagHelperSerializesThrowsInvalidExceptionWhenActionNotSnakeCase(Type type)
    {
        // Arrange
        var (concrete, inputAttributes, expectedPropertyMap) = GetExpectedAttributes(type);
        inputAttributes.SetAttribute("govg4-action", "NOTSNAKECASE");
        concrete.Action = "NOTSNAKECASE";
        var (context, output) = CreateTagHelperContextAndOutput("button", inputAttributes);

        // Act
        await Assert.ThrowsAsync<GovTagHelperBase.GovAnalyticInvalidParameterException>(async () =>
            await concrete.ProcessAsync(context, output));
    }

    [Theory]
    [InlineData(typeof(GovSelectContentTagHelper))]
    [InlineData(typeof(GovImpressionTagHelper))]
    [InlineData(typeof(GovNavigationTagHelper))]
    public async Task TagHelperSerializesThrowsParameterExceptionWhenActionIsEmpty(Type type)
    {
        // Arrange
        var (concrete, inputAttributes, expectedPropertyMap) = GetExpectedAttributes(type);
        inputAttributes.SetAttribute("govg4-action", "");
        concrete.Action = "";
        var (context, output) = CreateTagHelperContextAndOutput("button", inputAttributes);

        // Act
        await Assert.ThrowsAsync<GovTagHelperBase.GovAnalyticsMissingParameterException>(async () =>
            await concrete.ProcessAsync(context, output));
    }

    [Theory]
    [InlineData(typeof(GovSelectContentTagHelper))]
    [InlineData(typeof(GovImpressionTagHelper))]
    [InlineData(typeof(GovNavigationTagHelper))]
    public async Task TagHelperSerializesThrowsParameterExceptionWhenSectionIsEmpty(Type type)
    {
        // Arrange
        var (concrete, inputAttributes, expectedPropertyMap) = GetExpectedAttributes(type);
        inputAttributes.SetAttribute("govg4-action", "");
        concrete.Section = "";
        var (context, output) = CreateTagHelperContextAndOutput("button", inputAttributes);

        // Act
        await Assert.ThrowsAsync<GovTagHelperBase.GovAnalyticsMissingParameterException>(async () =>
            await concrete.ProcessAsync(context, output));
    }

    [Theory]
    [InlineData(typeof(GovSelectContentTagHelper))]
    [InlineData(typeof(GovImpressionTagHelper))]
    [InlineData(typeof(GovNavigationTagHelper))]
    public async Task TagHelperSerializesThrowsParameterExceptionWhenMetricValueWithoutName(Type type)
    {
        // Arrange
        var (concrete, inputAttributes, expectedPropertyMap) = GetExpectedAttributes(type);
        concrete.MetricName = "";
        concrete.MetricValue = 1;
        var (context, output) = CreateTagHelperContextAndOutput("button", inputAttributes);

        // Act
        await Assert.ThrowsAsync<GovTagHelperBase.GovAnalyticsMissingParameterException>(async () =>
            await concrete.ProcessAsync(context, output));
    }

    [Theory]
    [InlineData(typeof(GovSelectContentTagHelper))]
    [InlineData(typeof(GovImpressionTagHelper))]
    [InlineData(typeof(GovNavigationTagHelper))]
    public async Task TagHelperSerializesThrowsParameterExceptionWhenMetricNameWithoutValue(Type type)
    {
        // Arrange
        var (concrete, inputAttributes, expectedPropertyMap) = GetExpectedAttributes(type);
        concrete.MetricName = "Bobs";
        concrete.MetricValue = null;
        var (context, output) = CreateTagHelperContextAndOutput("button", inputAttributes);

        // Act
        await Assert.ThrowsAsync<GovTagHelperBase.GovAnalyticsMissingParameterException>(async () =>
            await concrete.ProcessAsync(context, output));
    }

    [Theory]
    [InlineData(typeof(GovSelectContentTagHelper))]
    [InlineData(typeof(GovImpressionTagHelper))]
    [InlineData(typeof(GovNavigationTagHelper))]
    public async Task TagHelperSerializesThrowsParameterExceptionWhenGeneratedUiNameContainsHtml(Type type)
    {
        // Arrange
        var (concrete, inputAttributes, _) = GetExpectedAttributes(type);
        concrete.UiText = "";

        var context = new TagHelperContext(
            tagName: "button",
            allAttributes: inputAttributes,
            items: new Dictionary<object, object>(),
            uniqueId: "test-id");

        var childContent = new DefaultTagHelperContent();
        childContent.SetHtmlContent("<h1><span>Bob</span></h1>");

        var output = new TagHelperOutput(
            "button",
            inputAttributes,
            (useCachedResult, encoder) => Task.FromResult<TagHelperContent>(childContent));

        // Act & Assert
        await Assert.ThrowsAsync<GovTagHelperBase.GovAnalyticsMissingParameterException>(() =>
            concrete.ProcessAsync(context, output));
    }
}
