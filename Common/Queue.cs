using System.Text.Json;
using System.Threading.Tasks;
using RabbitMQ.Client;
namespace SocietyHub;

public static class Queue
{
    public static async Task Publish(string subject, string message, object residentId = null)
    {
        var factory = new ConnectionFactory { HostName = "localhost" };
        await using var connection = await factory.CreateConnectionAsync();
        await using var channel = await connection.CreateChannelAsync();
        await channel.QueueDeclareAsync("notifications", durable: true, exclusive: false, autoDelete: false);
        var body = JsonSerializer.SerializeToUtf8Bytes(new { subject, message, residentId = residentId?.ToString() ?? "" });
        await channel.BasicPublishAsync("", "notifications", false, new BasicProperties { Persistent = true }, body);
    }
}