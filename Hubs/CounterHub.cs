using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;

namespace PetBattleDraft.Hubs;

public class CounterHub : Hub
{
    private static int _counter = 0;
    private static readonly ConcurrentDictionary<string, string> ActiveSessions = new();

    // Method clients can call
    public async Task Increment()
    {
        _counter++;
        await Clients.All.SendAsync("ReceiveCounterUpdate", _counter);
    }

    public async Task ConnectToNewSession()
    {
        var connectionId = Context.ConnectionId;
        var activeSession = ActiveSessions.FirstOrDefault(x => x.Key == connectionId);
        if (activeSession.Key != null)
        {
            await Clients.Caller.SendAsync(HubConstants.SuccessfullyConnectedMethod, activeSession.Key);
        }

        var sessionCode = Guid.NewGuid().ToString();
        if (ActiveSessions.TryAdd(connectionId, sessionCode))
        {
            await Groups.AddToGroupAsync(connectionId, sessionCode);
            await Clients.Caller.SendAsync(HubConstants.SuccessfullyConnectedMethod, sessionCode);

            Console.WriteLine($"Session {sessionCode} created by {connectionId}");
        }
        else
        {
            await Clients.Caller.SendAsync(HubConstants.ErrorMethod,
                "Session code already exists. Please try again later");
        }
    }

    public async Task ConnectToExistingSession(string sessionCode)
    {
        var connectionId = Context.ConnectionId;
        var activeSession = ActiveSessions.FirstOrDefault(x => x.Key == connectionId);
        
        if (activeSession.Key != null)
        {
            await Clients.Caller.SendAsync(HubConstants.SuccessfullyConnectedMethod, activeSession.Key);
        }
        else
        {
            ActiveSessions.TryAdd(connectionId, sessionCode);
            await Groups.AddToGroupAsync(connectionId, sessionCode);
            await Clients.Caller.SendAsync(HubConstants.SuccessfullyConnectedMethod, sessionCode);    
        }
    }

    public async Task GetPlayersInSession()
    {
        var connectionId = Context.ConnectionId;
        var activeSession = ActiveSessions.FirstOrDefault(x => x.Key == connectionId);

        if (activeSession.Key is null)
        {
            await Clients.Caller.SendAsync(HubConstants.ErrorMethod, "You are not in a session.");
        }
        else
        {
            var playersInSession =
                ActiveSessions.Where(x => x.Value == activeSession.Value).Select(x => x.Key).ToList();

            await Clients.Caller.SendAsync(HubConstants.PlayersInSessionMethod, playersInSession);
        }
    }
    
    public override async Task OnConnectedAsync()
    {
        await Clients.Caller.SendAsync("ReceiveCounterUpdate", _counter);
        await base.OnConnectedAsync();
    }
}