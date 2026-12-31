using ClosedXML.Excel;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Milvasoft.Attributes.Annotations;
using Milvasoft.Components.Rest.MilvaResponse;
using Storeasy.Application.Dtos.UserDtos;
using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Constants;
using Storeasy.Domain.Enums;
using Storeasy.UnitTests.TestSupport;
using System.ComponentModel;

namespace Storeasy.UnitTests.UtilsTests;

/// <summary>
/// The workbook an export creates: the columns, the texts and the formats of the cells.
/// </summary>
[Trait("Utils Unit Tests", "Excel export.")]
public class ExportServiceTests
{
    private static readonly DateTime _date = new(2026, 3, 4, 5, 6, 7, DateTimeKind.Utc);

    private readonly DefaultHttpContext _httpContext = new();

    [Fact]
    public void Export_ShouldWriteTheVisiblePropertiesInTheirOrder_WithoutTheId()
    {
        // Act
        var sheet = Export([new ExportRow()]);

        // Assert
        Row(sheet, 1).Should().Equal("Name", "Note", "Owner", "Price", "Amount", "Discount", "CreatedAt", "DeletedAt", "ChangedAt", "IsActive", "UserType", "Label", "Tag", "CreatorUserName");
        sheet.Row(1).CellsUsed().Should().OnlyContain(cell => cell.Style.Font.Bold && cell.Style.Fill.BackgroundColor.Equals(XLColor.LightGray));
        sheet.Name.Should().Be("Sheet1");
    }

    [Fact]
    public void Export_ShouldWriteEveryValueAsText()
    {
        // Arrange
        var row = new ExportRow
        {
            Id = 7,
            Name = "First",
            Note = "note",
            Owner = new ExportOwner { Name = "Owner" },
            Price = 1234.5m,
            Amount = 10.25m,
            Discount = 3.5m,
            CreatedAt = _date,
            DeletedAt = _date,
            ChangedAt = new DateTimeOffset(_date),
            IsActive = true,
            UserType = UserType.Manager,
            Tag = "tag",
            CreatorUserName = "creator"
        };

        // Act
        var sheet = Export([row]);

        // Assert
        Row(sheet, 2).Should().Equal("First",
                                     "note",
                                     "Owner",
                                     row.Price.ToString(),
                                     row.Amount.ToString(),
                                     row.Discount.ToString(),
                                     row.CreatedAt.ToString(),
                                     row.DeletedAt.ToString(),
                                     row.ChangedAt.ToString(),
                                     row.IsActive.ToString(),
                                     row.UserType.ToString(),
                                     "First / Owner (tag)",
                                     "tag",
                                     "creator");
        sheet.Row(2).CellsUsed().Should().OnlyContain(cell => cell.DataType == XLDataType.Text);
    }

    [Fact]
    public void Export_ShouldWriteTheDefaultValueOnlyForADisplayFormatWithoutValue()
    {
        // Act
        var sheet = Export([new ExportRow { Name = "First" }]);

        // Assert: "note" and the decimals have a default value too, but no display format that is used.
        var cells = Row(sheet, 2);

        cells[1].Should().BeEmpty();
        cells[2].Should().Be("-");
        cells[3].Should().Be("0");
        cells[5].Should().BeEmpty();
        cells[7].Should().BeEmpty();
        cells[11].Should().Be("?");
    }

    [Fact]
    public void Export_ShouldFormatTheDateColumns()
    {
        // Act
        var sheet = Export([new ExportRow { CreatedAt = _date, DeletedAt = _date, ChangedAt = new DateTimeOffset(_date) }]);

        // Assert
        for (var column = 7; column <= 9; column++)
            sheet.Cell(2, column).Style.NumberFormat.Format.Should().Be("yyyy-MM-dd HH:mm:ss");

        sheet.Cell(2, 1).Style.NumberFormat.Format.Should().BeEmpty();
    }

    [Theory]
    [InlineData("=1+1")]
    [InlineData("+90 555 000 00 00")]
    [InlineData("-5")]
    [InlineData("@name")]
    [InlineData("007")]
    public void Export_ShouldNotTurnATextIntoAFormulaOrANumber(string text)
    {
        // Act
        var sheet = Export([new ExportRow { Name = text }]);

        // Assert
        sheet.Cell(2, 1).HasFormula.Should().BeFalse();
        sheet.Cell(2, 1).DataType.Should().Be(XLDataType.Text);
        sheet.Cell(2, 1).GetString().Should().Be(text);
    }

    [Fact]
    public void Export_ShouldWriteEveryRowAndNameTheSheet()
    {
        // Arrange
        var rows = Enumerable.Range(1, 250).Select(i => new ExportRow { Id = i, Name = $"Row {i}" }).ToList();

        // Act
        var sheet = Export(rows, "Exports");

        // Assert
        sheet.Name.Should().Be("Exports");
        sheet.LastRowUsed().RowNumber().Should().Be(251);
        sheet.Cell(251, 1).GetString().Should().Be("Row 250");
    }

    [Fact]
    public void Export_ShouldFollowTheMetadataOfTheUserList()
    {
        // Arrange
        var user = new UserListDto { Id = 1, UserName = "test-user", Email = "test@example.com", Name = "Test", Surname = "User", UserType = UserType.AppUser, LockoutEnd = new DateTimeOffset(_date) };

        // Act
        var sheet = Export([user]);

        // Assert: the headers are the resource keys "{list}.{property}" here.
        var cells = Row(sheet, 1).Zip(Row(sheet, 2)).ToDictionary(cell => cell.First.Split('.')[^1], cell => cell.Second);

        cells.Should().NotContainKeys("Id", "Projection");
        cells["UserName"].Should().Be("test-user");
        cells["Email"].Should().Be("test@example.com");
        cells["Name"].Should().Be("Test");
        cells["Surname"].Should().Be("User");
        cells["UserType"].Should().Be(nameof(UserType.AppUser));
        cells["LockoutEnd"].Should().Be(user.LockoutEnd.ToString());
        cells["IsLocked"].Should().Be(bool.FalseString);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Export_ShouldReturnNull_WhenThereIsNoData(bool empty)
    {
        // Arrange
        using var serviceProvider = InfrastructureServices.Create(_httpContext);
        using var scope = serviceProvider.CreateScope();

        var response = ListResponse<ExportRow>.Success(empty ? [] : null);

        // Act
        var stream = scope.ServiceProvider.GetRequiredService<IExportService>().ExportToExcel(response);

        // Assert
        stream.Should().BeNull();
        _httpContext.Request.Headers.Should().NotContainKey(GlobalConstant.GenerateMetadataHeaderKey);
    }

    private IXLWorksheet Export<T>(List<T> rows, string pageName = null) where T : class
    {
        using var serviceProvider = InfrastructureServices.Create(_httpContext);
        using var scope = serviceProvider.CreateScope();

        using var stream = scope.ServiceProvider.GetRequiredService<IExportService>().ExportToExcel(ListResponse<T>.Success(rows), pageName);

        stream.Position.Should().Be(0);
        _httpContext.Request.Headers.Should().NotContainKey(GlobalConstant.GenerateMetadataHeaderKey);

        return new XLWorkbook(stream).Worksheets.Single();
    }

    private static List<string> Row(IXLWorksheet sheet, int row)
        => [.. Enumerable.Range(1, sheet.LastColumnUsed().ColumnNumber()).Select(column => sheet.Cell(row, column).GetString())];

    public class ExportRowBase
    {
        public int Id { get; set; }

        public string CreatorUserName { get; set; }
    }

    public class ExportRow : ExportRowBase
    {
        public string Name { get; set; }

        [ClientDefaultValue("-")]
        public string Note { get; set; }

        [DisplayFormat("{owner.name}")]
        [ClientDefaultValue("-")]
        public ExportOwner Owner { get; set; }

        public decimal Price { get; set; }

        [DisplayFormat("{amount} $")]
        public decimal Amount { get; set; }

        [DisplayFormat("{discount} %")]
        [ClientDefaultValue("-")]
        public decimal? Discount { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? DeletedAt { get; set; }

        public DateTimeOffset? ChangedAt { get; set; }

        [Browsable(false)]
        public string Hidden { get; set; } = "hidden";

        public bool IsActive { get; set; }

        public UserType UserType { get; set; }

        [DisplayFormat("{name} / {owner.name} ({tag})")]
        [ClientDefaultValue("?")]
        public string Label { get; set; }

        public string Tag { get; set; }
    }

    public class ExportOwner
    {
        public string Name { get; set; }
    }
}
