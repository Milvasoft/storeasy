using FluentAssertions;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Milvasoft.Components.CQRS.Validation;
using Milvasoft.Components.Rest.Enums;
using Milvasoft.Components.Rest.MilvaResponse;
using Storeasy.Application;
using Storeasy.Application.Behaviours;
using Storeasy.Application.Dtos.RoleDtos;
using Storeasy.Application.Features.Account.Logout;
using Storeasy.Application.Features.Roles.CreateRole;
using Storeasy.Application.Features.Roles.GetRoleList;
using Storeasy.Application.Utils.Constants;
using Storeasy.UnitTests.TestSupport;

namespace Storeasy.UnitTests.UtilsTests;

/// <summary>
/// The validation behavior with the registrations of the application: a request that fails its validator never reaches the
/// handler and is answered with the 400 envelope.
/// </summary>
[Trait("Utils Unit Tests", "Validation behavior.")]
public class ValidationBehaviorTests
{
    private readonly DefaultHttpContext _httpContext = new();

    [Fact]
    public async Task InvalidRequest_ShouldBeAnsweredWithTheValidationMessages()
    {
        // Act
        var (response, handled) = await SendAsync<CreateRoleCommand, Response<int>>(new CreateRoleCommand());

        // Assert
        handled.Should().BeFalse();
        AssertValidationFailure(response, $"{MessageKey.CannotBeEmpty}|{MessageKey.GlobalName}");
        response.Metadatas.Should().BeNullOrEmpty();
    }

    [Fact]
    public async Task InvalidRequest_ShouldBeAnsweredWithTheValidationMessages_WhenTheResponseHasNoData()
    {
        // Act
        var (response, handled) = await SendAsync<LogoutCommand, Response>(new LogoutCommand { UserName = "test-user" });

        // Assert
        handled.Should().BeFalse();
        response.Messages.Should().Contain(m => m.Message == MessageKey.PossibleUIError);
        AssertValidationFailure(response, [.. response.Messages.Select(m => m.Message).Distinct()]);
    }

    [Fact]
    public async Task InvalidRequest_ShouldBeAnsweredWithTheMetadataOfTheData_WhenTheClientAsksForIt()
    {
        // Arrange
        _httpContext.Request.Headers[GlobalConstant.GenerateMetadataHeaderKey] = "true";

        var validator = new InlineValidator<GetRoleListQuery>();

        validator.RuleFor(q => q.PageNumber).NotNull().WithMessage(MessageKey.InvalidParameterException);

        // Act
        var (response, handled) = await SendAsync<GetRoleListQuery, ListResponse<RoleListDto>>(new GetRoleListQuery(), validator);

        // Assert
        handled.Should().BeFalse();
        AssertValidationFailure(response, MessageKey.InvalidParameterException);
        response.Metadatas.Should().Contain(m => m.Name.Equals(nameof(RoleListDto.Name), StringComparison.OrdinalIgnoreCase), "the metadata describes the data also when there is none");
    }

    [Fact]
    public async Task ValidRequest_ShouldReachTheHandler()
    {
        // Act
        var (response, handled) = await SendAsync<CreateRoleCommand, Response<int>>(new CreateRoleCommand { Name = "Viewer" });

        // Assert
        handled.Should().BeTrue();
        response.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Validation_ShouldRunAfterTheAccessChecks()
    {
        // Arrange
        using var serviceProvider = CreateServices();
        using var scope = serviceProvider.CreateScope();

        // Act
        var behaviors = scope.ServiceProvider.GetServices<IPipelineBehavior<CreateRoleCommand, Response<int>>>();

        // Assert
        behaviors.Select(b => b.GetType().GetGenericTypeDefinition()).Should().Equal(typeof(OrganizationAccessBehavior<,>), typeof(VerifiedEmailBehavior<,>), typeof(ValidationBehaviorForResponse<,>));
    }

    private static void AssertValidationFailure(Response response, params string[] messages)
    {
        response.IsSuccess.Should().BeFalse();
        response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        response.Messages.Select(m => m.Message).Should().Equal(messages);
        response.Messages.Should().OnlyContain(m => m.Key == string.Empty && m.Type == MessageType.Validation);
    }

    private ServiceProvider CreateServices(Action<IServiceCollection> configureServices = null) => InfrastructureServices.Create(_httpContext, services =>
    {
        services.AddApplicationServices([ApplicationAssembly.Assembly]);

        configureServices?.Invoke(services);
    });

    private async Task<(TResponse Response, bool Handled)> SendAsync<TRequest, TResponse>(TRequest request, IValidator<TRequest> additionalValidator = null)
        where TRequest : IRequest<TResponse>
        where TResponse : Response, new()
    {
        using var serviceProvider = CreateServices(services =>
        {
            if (additionalValidator != null)
                services.AddSingleton(additionalValidator);
        });
        using var scope = serviceProvider.CreateScope();

        var behavior = scope.ServiceProvider.GetServices<IPipelineBehavior<TRequest, TResponse>>().OfType<ValidationBehaviorForResponse<TRequest, TResponse>>().Should().ContainSingle().Subject;
        var handled = false;

        var response = await behavior.Handle(request, _ =>
        {
            handled = true;

            return Task.FromResult(new TResponse { IsSuccess = true });
        }, TestContext.Current.CancellationToken);

        return (response, handled);
    }
}
