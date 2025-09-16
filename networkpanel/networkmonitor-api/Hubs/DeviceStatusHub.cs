using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace networkmonitor_api.Hubs
{
    [Authorize]
    public class DeviceStatusHub :Hub
    {
        public async Task JoinGroup(string groupName)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
        }

        public async Task LeaveGroup(string groupName)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
        }

        public override async Task OnConnectedAsync()
        {
           
            await Groups.AddToGroupAsync(Context.ConnectionId, "DeviceMonitoring");
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
          
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, "DeviceMonitoring");
            await base.OnDisconnectedAsync(exception);
        }
    }
}
    

