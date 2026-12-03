using System.Text.Json;
using Backend.Application.Authorization;
using Backend.Application.Dtos.Agent;
using Backend.Application.Dtos.Events;
using Backend.Application.Dtos.Role;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces;
using Backend.Application.Services;
using Backend.Domain.Models;
using Backend.Infrastructure.Interfaces;
using Google.GenAI.Types;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace Backend.Application.Tests;

public sealed class AgentToolRegistryTests
{
    [Fact]
    public void Discovery_OnlyReturnsToolsAllowedByCurrentPermissions()
    {
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(user => user.DoesUserHasPermission(It.IsAny<string>()))
            .Returns((string permission) => permission == Permissions.Events.Create);
        var registry = CreateRegistry(currentUser.Object);

        var available = registry.GetAvailableTools();
        var declarations = registry.GetModelTools(available).Single().FunctionDeclarations!;

        Assert.Contains(available, tool => tool.Name == "create_event");
        Assert.DoesNotContain(available, tool => tool.Name == "create_registration");
        Assert.DoesNotContain(available, tool => tool.Name == "create_role");
        Assert.Contains(declarations, declaration => declaration.Name == "create_event");
        Assert.DoesNotContain(declarations, declaration => declaration.Name == "update_event");
    }

    [Fact]
    public void Discovery_OnlyReturnsRoleToolsForAdministrators()
    {
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(user => user.DoesUserHasRole("Admin")).Returns(true);
        var registry = CreateRegistry(currentUser.Object);

        var available = registry.GetAvailableTools();
        var declarations = registry.GetModelTools(available).Single().FunctionDeclarations!;

        Assert.Contains(available, tool => tool.Name == "create_role");
        Assert.Contains(available, tool => tool.Name == "get_roles");
        Assert.Contains(available, tool => tool.Name == "get_permissions");
        Assert.Contains(declarations, declaration => declaration.Name == "create_role");
    }

    [Fact]
    public async Task Execution_RechecksPermissionImmediatelyBeforeCallingService()
    {
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(user => user.DoesUserHasPermission(It.IsAny<string>())).Returns(false);
        var events = new Mock<IEventService>();
        var registry = CreateRegistry(currentUser.Object, events: events.Object);
        var tool = registry.Find("create_event")!;
        using var args = JsonDocument.Parse(
            """{"title":"Summit","location":"Expo Center","categoryId":1,"startTime":"2027-03-15T10:00:00Z","endTime":"2027-03-15T18:00:00Z"}""");

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            registry.ExecuteAsync(tool, args.RootElement, CancellationToken.None));

        events.Verify(service => service.CreateEventAsync(
            It.IsAny<EventUpsertRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public void Validation_RejectsMissingAndUnknownArguments()
    {
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(user => user.DoesUserHasPermission(It.IsAny<string>())).Returns(true);
        var registry = CreateRegistry(currentUser.Object);
        var tool = registry.Find("create_event")!;
        using var missing = JsonDocument.Parse("""{"title":"Summit"}""");
        using var unknown = JsonDocument.Parse(
            """{"title":"Summit","location":"Expo Center","categoryId":1,"startTime":"2027-03-15T10:00:00Z","endTime":"2027-03-15T18:00:00Z","userId":55}""");

        Assert.Throws<BadRequestException>(() => registry.ValidateArguments(tool, missing.RootElement));
        Assert.Throws<BadRequestException>(() => registry.ValidateArguments(tool, unknown.RootElement));
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsTheApplicationServiceResult()
    {
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(user => user.DoesUserHasPermission(Permissions.Events.Create)).Returns(true);
        var expected = CreateEventResponse();
        var events = new Mock<IEventService>();
        events.Setup(service => service.CreateEventAsync(
                It.IsAny<EventUpsertRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        var registry = CreateRegistry(currentUser.Object, events: events.Object);
        using var args = JsonDocument.Parse(
            """{"title":"Summit","location":"Expo Center","categoryId":1,"startTime":"2027-03-15T10:00:00Z","endTime":"2027-03-15T18:00:00Z"}""");

        var result = await registry.ExecuteAsync(
            registry.Find("create_event")!, args.RootElement, CancellationToken.None);

        Assert.Same(expected, result);
    }

    [Fact]
    public async Task RoleToolExecution_RechecksAdminRoleBeforeCallingService()
    {
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(user => user.DoesUserHasRole("Admin")).Returns(false);
        var roles = new Mock<IRoleManagementService>();
        var registry = CreateRegistry(currentUser.Object, roles: roles.Object);
        var tool = registry.Find("create_role")!;
        using var args = JsonDocument.Parse("""{"name":"Event Coordinator"}""");

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            registry.ExecuteAsync(tool, args.RootElement, CancellationToken.None));

        roles.Verify(service => service.CreateRoleAsync(
            It.IsAny<CreateRoleRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Agent_PreservesConversationAndProcessesFunctionCallResults()
    {
        var user = new Mock<ICurrentUserService>();
        user.Setup(service => service.GetCurrentUserId()).Returns(42);
        user.Setup(service => service.DoesUserHasPermission(It.IsAny<string>()))
            .Returns((string permission) => permission == Permissions.Events.Create);
        var events = new Mock<IEventService>();
        events.Setup(service => service.CreateEventAsync(
                It.IsAny<EventUpsertRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateEventResponse());
        var registry = CreateRegistry(user.Object, events: events.Object);
        var repository = CreateConversationRepository();
        var llm = new Mock<IIntelligenceService>();
        var requests = new List<List<Content>>();
        var streamCount = 0;
        llm.Setup(service => service.GenerateStreamAsync(
                It.IsAny<List<Content>>(),
                It.IsAny<GenerateContentConfig>(),
                It.IsAny<CancellationToken>()))
            .Returns((List<Content> contents, GenerateContentConfig _, CancellationToken _) =>
            {
                requests.Add(contents.ToList());
                return streamCount++ == 0
                    ? Chunks(FunctionCallResponse("create_event", CreateEventArguments()))
                    : Chunks(TextResponse("Your event was created successfully."));
            });
        var agent = new AgentService(
            llm.Object,
            repository.Object,
            registry,
            user.Object,
            NullLogger<AgentService>.Instance);
        var conversationId = Guid.NewGuid();

        var firstEvents = await Collect(agent.ProcessAsync(
            new AgentChatRequest { Message = "Create an event.", ConversationId = conversationId },
            CancellationToken.None));
        var secondEvents = await Collect(agent.ProcessAsync(
            new AgentChatRequest { Message = "It is called Summit.", ConversationId = conversationId },
            CancellationToken.None));

        Assert.Contains(firstEvents, item => item.Type == "tool_completed");
        Assert.Contains(secondEvents, item => item.Type == "completed");
        Assert.Contains(
            requests[1].SelectMany(content => content.Parts ?? []).Where(part => part.Text is not null),
            part => part.Text!.Contains("Create an event.", StringComparison.Ordinal));
        Assert.Contains(
            requests[1].SelectMany(content => content.Parts ?? []).Where(part => part.FunctionResponse is not null),
            part => part.FunctionResponse!.Name == "create_event");
    }

    [Fact]
    public async Task Agent_RequiresAndHonorsExplicitConfirmationBeforeUpdate()
    {
        var user = new Mock<ICurrentUserService>();
        user.Setup(service => service.GetCurrentUserId()).Returns(42);
        user.Setup(service => service.DoesUserHasPermission(It.IsAny<string>()))
            .Returns((string permission) => permission == Permissions.Events.UpdateOwn);
        var events = new Mock<IEventService>();
        events.Setup(service => service.UpdateEventAsync(
                It.IsAny<int>(), It.IsAny<EventUpsertRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateEventResponse());
        var registry = CreateRegistry(user.Object, events: events.Object);
        var repository = CreateConversationRepository();
        var llm = new Mock<IIntelligenceService>();
        llm.Setup(service => service.GenerateStreamAsync(
                It.IsAny<List<Content>>(),
                It.IsAny<GenerateContentConfig>(),
                It.IsAny<CancellationToken>()))
            .Returns(Chunks(FunctionCallResponse("update_event", UpdateEventArguments())));
        var agent = new AgentService(
            llm.Object,
            repository.Object,
            registry,
            user.Object,
            NullLogger<AgentService>.Instance);
        var conversationId = Guid.NewGuid();

        var pendingEvents = await Collect(agent.ProcessAsync(
            new AgentChatRequest { Message = "Move my event to the expo center.", ConversationId = conversationId },
            CancellationToken.None));

        events.Verify(service => service.UpdateEventAsync(
            It.IsAny<int>(), It.IsAny<EventUpsertRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.Contains(pendingEvents, item => item.Type == "awaiting_confirmation");

        var confirmedEvents = await Collect(agent.ProcessAsync(
            new AgentChatRequest { Message = "yes", ConversationId = conversationId },
            CancellationToken.None));

        events.Verify(service => service.UpdateEventAsync(
            7, It.IsAny<EventUpsertRequest>(), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Contains(confirmedEvents, item => item.Type == "tool_completed");
    }

    [Fact]
    public async Task Agent_RequiresConfirmationBeforeCreatingRole()
    {
        var user = new Mock<ICurrentUserService>();
        user.Setup(service => service.GetCurrentUserId()).Returns(42);
        user.Setup(service => service.DoesUserHasRole("Admin")).Returns(true);
        var roles = new Mock<IRoleManagementService>();
        roles.Setup(service => service.CreateRoleAsync(
                It.IsAny<CreateRoleRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RoleResponse(12, "Event Coordinator", null, true, []));
        var registry = CreateRegistry(user.Object, roles: roles.Object);
        var repository = CreateConversationRepository();
        var llm = new Mock<IIntelligenceService>();
        llm.Setup(service => service.GenerateStreamAsync(
                It.IsAny<List<Content>>(),
                It.IsAny<GenerateContentConfig>(),
                It.IsAny<CancellationToken>()))
            .Returns(Chunks(FunctionCallResponse(
                "create_role",
                new Dictionary<string, object> { ["name"] = "Event Coordinator" })));
        var agent = new AgentService(
            llm.Object,
            repository.Object,
            registry,
            user.Object,
            NullLogger<AgentService>.Instance);
        var conversationId = Guid.NewGuid();

        var pendingEvents = await Collect(agent.ProcessAsync(
            new AgentChatRequest { Message = "Create a role called Event Coordinator.", ConversationId = conversationId },
            CancellationToken.None));

        Assert.Contains(pendingEvents, activity =>
            activity.Type == "awaiting_confirmation" &&
            activity.Message.Contains("Event Coordinator", StringComparison.Ordinal));
        roles.Verify(service => service.CreateRoleAsync(
            It.IsAny<CreateRoleRequest>(), It.IsAny<CancellationToken>()), Times.Never);

        var confirmedEvents = await Collect(agent.ProcessAsync(
            new AgentChatRequest { Message = "yes", ConversationId = conversationId },
            CancellationToken.None));

        roles.Verify(service => service.CreateRoleAsync(
            It.Is<CreateRoleRequest>(request => request.Name == "Event Coordinator"),
            It.IsAny<CancellationToken>()), Times.Once);
        Assert.Contains(confirmedEvents, activity => activity.Type == "tool_completed");
    }

    [Fact]
    public async Task Agent_DoesNotPartiallyExecuteMultiToolRequestWhenConfirmationIsRequired()
    {
        var user = new Mock<ICurrentUserService>();
        user.Setup(service => service.GetCurrentUserId()).Returns(42);
        user.Setup(service => service.DoesUserHasPermission(It.IsAny<string>()))
            .Returns((string permission) =>
                permission == Permissions.Events.Create || permission == Permissions.Events.UpdateOwn);
        var events = new Mock<IEventService>();
        var registry = CreateRegistry(user.Object, events: events.Object);
        var repository = CreateConversationRepository();
        var llm = new Mock<IIntelligenceService>();
        var response = new GenerateContentResponse
        {
            Candidates =
            [
                new Candidate
                {
                    Content = new Content
                    {
                        Parts =
                        [
                            new Part
                            {
                                FunctionCall = new FunctionCall
                                {
                                    Name = "create_event",
                                    Args = CreateEventArguments()
                                }
                            },
                            new Part
                            {
                                FunctionCall = new FunctionCall
                                {
                                    Name = "update_event",
                                    Args = UpdateEventArguments()
                                }
                            }
                        ]
                    }
                }
            ]
        };
        llm.Setup(service => service.GenerateStreamAsync(
                It.IsAny<List<Content>>(),
                It.IsAny<GenerateContentConfig>(),
                It.IsAny<CancellationToken>()))
            .Returns(Chunks(response));
        var agent = new AgentService(
            llm.Object,
            repository.Object,
            registry,
            user.Object,
            NullLogger<AgentService>.Instance);

        var activities = await Collect(agent.ProcessAsync(
            new AgentChatRequest { Message = "Create and update an event.", ConversationId = Guid.NewGuid() },
            CancellationToken.None));

        Assert.Contains(activities, activity => activity.Type == "awaiting_input");
        events.Verify(service => service.CreateEventAsync(
            It.IsAny<EventUpsertRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        events.Verify(service => service.UpdateEventAsync(
            It.IsAny<int>(), It.IsAny<EventUpsertRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Agent_PersistsFollowUpQuestionsAndReusesConversationContext()
    {
        var user = new Mock<ICurrentUserService>();
        user.Setup(service => service.GetCurrentUserId()).Returns(42);
        var registry = CreateRegistry(user.Object);
        var repository = CreateConversationRepository();
        var llm = new Mock<IIntelligenceService>();
        var requests = new List<List<Content>>();
        var responseCount = 0;
        llm.Setup(service => service.GenerateStreamAsync(
                It.IsAny<List<Content>>(),
                It.IsAny<GenerateContentConfig>(),
                It.IsAny<CancellationToken>()))
            .Returns((List<Content> contents, GenerateContentConfig _, CancellationToken _) =>
            {
                requests.Add(contents.ToList());
                return responseCount++ == 0
                    ? Chunks(TextResponse("What date should I schedule it for?"))
                    : Chunks(TextResponse("Thanks, I have the date."));
            });
        var agent = new AgentService(
            llm.Object,
            repository.Object,
            registry,
            user.Object,
            NullLogger<AgentService>.Instance);
        var conversationId = Guid.NewGuid();

        var firstEvents = await Collect(agent.ProcessAsync(
            new AgentChatRequest { Message = "Create an event called AI Summit.", ConversationId = conversationId },
            CancellationToken.None));
        var secondEvents = await Collect(agent.ProcessAsync(
            new AgentChatRequest { Message = "March 15, 2027.", ConversationId = conversationId },
            CancellationToken.None));

        Assert.Contains(firstEvents, item => item.Type == "awaiting_input");
        Assert.Contains(
            requests[1].SelectMany(content => content.Parts ?? []).Where(part => part.Text is not null),
            part => part.Text!.Contains("Create an event called AI Summit.", StringComparison.Ordinal));
        Assert.Contains(
            requests[1].SelectMany(content => content.Parts ?? []).Where(part => part.Text is not null),
            part => part.Text!.Contains("What date should I schedule it for?", StringComparison.Ordinal));
        Assert.Contains(secondEvents, item => item.Type == "completed");
    }

    [Fact]
    public async Task Agent_AnswersGeneralQuestionsWithoutCallingApplicationTools()
    {
        var user = new Mock<ICurrentUserService>();
        user.Setup(service => service.GetCurrentUserId()).Returns(42);
        var registry = CreateRegistry(user.Object);
        var repository = CreateConversationRepository();
        var llm = new Mock<IIntelligenceService>();
        llm.Setup(service => service.GenerateStreamAsync(
                It.IsAny<List<Content>>(),
                It.IsAny<GenerateContentConfig>(),
                It.IsAny<CancellationToken>()))
            .Returns(Chunks(TextResponse("I'm Gatherly's event-management assistant. I can answer questions and help with event tasks.")));
        var agent = new AgentService(
            llm.Object,
            repository.Object,
            registry,
            user.Object,
            NullLogger<AgentService>.Instance);

        var activities = await Collect(agent.ProcessAsync(
            new AgentChatRequest { Message = "What are you?", ConversationId = Guid.NewGuid() },
            CancellationToken.None));

        Assert.Contains(activities, activity =>
            activity.Type == "response" &&
            activity.Message.Contains("event-management assistant", StringComparison.Ordinal));
        Assert.Contains(activities, activity => activity.Type == "completed");
    }

    [Fact]
    public async Task Agent_ReportsToolFailureWithoutClaimingTheOperationSucceeded()
    {
        var user = new Mock<ICurrentUserService>();
        user.Setup(service => service.GetCurrentUserId()).Returns(42);
        user.Setup(service => service.DoesUserHasPermission(It.IsAny<string>()))
            .Returns((string permission) => permission == Permissions.Events.ViewOwn);
        var events = new Mock<IEventService>();
        events.Setup(service => service.GetManagedEventAsync(99, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotFoundException("Event was not found."));
        var registry = CreateRegistry(user.Object, events: events.Object);
        var repository = CreateConversationRepository();
        var llm = new Mock<IIntelligenceService>();
        var streamCount = 0;
        llm.Setup(service => service.GenerateStreamAsync(
                It.IsAny<List<Content>>(),
                It.IsAny<GenerateContentConfig>(),
                It.IsAny<CancellationToken>()))
            .Returns((List<Content> _, GenerateContentConfig _, CancellationToken _) =>
                streamCount++ == 0
                    ? Chunks(FunctionCallResponse(
                        "get_event",
                        new Dictionary<string, object> { ["eventId"] = 99 }))
                    : Chunks(TextResponse("I couldn't find that event.")));
        var agent = new AgentService(
            llm.Object,
            repository.Object,
            registry,
            user.Object,
            NullLogger<AgentService>.Instance);

        var activities = await Collect(agent.ProcessAsync(
            new AgentChatRequest { Message = "Show event 99.", ConversationId = Guid.NewGuid() },
            CancellationToken.None));

        Assert.Contains(activities, activity =>
            activity.Type == "tool_failed" && activity.Message == "Event was not found.");
        Assert.Contains(activities, activity =>
            activity.Type == "response" && activity.Message == "I couldn't find that event.");
        events.Verify(service => service.GetManagedEventAsync(99, It.IsAny<CancellationToken>()), Times.Once);
    }

    private static AgentToolRegistry CreateRegistry(
        ICurrentUserService currentUser,
        IEventService? events = null,
        IRoleManagementService? roles = null) =>
        new(
            currentUser,
            events ?? Mock.Of<IEventService>(),
            Mock.Of<ITicketService>(),
            Mock.Of<IRegistrationService>(),
            Mock.Of<ICategoryService>(),
            roles ?? Mock.Of<IRoleManagementService>());

    private static Mock<IAgentConversationRepository> CreateConversationRepository()
    {
        AgentConversation? savedConversation = null;
        var repository = new Mock<IAgentConversationRepository>();
        repository.Setup(repo => repo.GetForUserAsync(
                It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns((Guid id, int userId, CancellationToken _) =>
                Task.FromResult(savedConversation?.Id == id && savedConversation.UserId == userId
                    ? savedConversation
                    : null));
        repository.Setup(repo => repo.SaveAsync(
                It.IsAny<AgentConversation>(), It.IsAny<CancellationToken>()))
            .Callback<AgentConversation, CancellationToken>((conversation, _) => savedConversation = conversation)
            .Returns(Task.CompletedTask);
        repository.Setup(repo => repo.AddAuditAsync(
                It.IsAny<AgentActionAudit>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return repository;
    }

    private static Dictionary<string, object> CreateEventArguments() => new()
    {
        ["title"] = "Summit",
        ["location"] = "Expo Center",
        ["categoryId"] = 1,
        ["startTime"] = "2027-03-15T10:00:00Z",
        ["endTime"] = "2027-03-15T18:00:00Z"
    };

    private static Dictionary<string, object> UpdateEventArguments()
    {
        var args = CreateEventArguments();
        args["eventId"] = 7;
        return args;
    }

    private static GenerateContentResponse FunctionCallResponse(
        string name,
        Dictionary<string, object> arguments) =>
        new()
        {
            Candidates =
            [
                new Candidate
                {
                    Content = new Content
                    {
                        Parts =
                        [
                            new Part
                            {
                                FunctionCall = new FunctionCall { Name = name, Args = arguments }
                            }
                        ]
                    }
                }
            ]
        };

    private static GenerateContentResponse TextResponse(string text) =>
        new()
        {
            Candidates =
            [
                new Candidate
                {
                    Content = new Content { Parts = [new Part { Text = text }] }
                }
            ]
        };

    private static async IAsyncEnumerable<GenerateContentResponse> Chunks(
        params GenerateContentResponse[] responses)
    {
        foreach (var response in responses)
        {
            yield return response;
            await Task.Yield();
        }
    }

    private static async Task<List<AgentActivityEvent>> Collect(
        IAsyncEnumerable<AgentActivityEvent> activities)
    {
        var result = new List<AgentActivityEvent>();
        await foreach (var activity in activities)
            result.Add(activity);
        return result;
    }

    private static EventResponse CreateEventResponse() =>
        new(
            7,
            42,
            "Test User",
            1,
            "Conferences",
            "Summit",
            null,
            "Expo Center",
            DateTimeOffset.Parse("2027-03-15T10:00:00Z"),
            DateTimeOffset.Parse("2027-03-15T18:00:00Z"),
            "Draft",
            []);
}
