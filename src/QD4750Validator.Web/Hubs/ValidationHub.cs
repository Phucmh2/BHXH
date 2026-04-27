using Microsoft.AspNetCore.SignalR;

namespace FHC.XMLCheckData.Web.Hubs;

public class ValidationHub : Hub
{
    public async Task SendProgress(string bangCode, int current, int total, string message)
        => await Clients.All.SendAsync("ReceiveProgress", bangCode, current, total, message);
}
