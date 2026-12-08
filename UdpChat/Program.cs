using System.Net;
using System.Net.Sockets;
using System.Text;
using UdpChat;

Console.InputEncoding = Encoding.UTF8;
Console.OutputEncoding = Encoding.UTF8;

UI.PrintSystem("=== UDP Чат ===");

int localPort = UI.ReadInt("Ваш локальный порт (например, 5001): ");
int remotePort = UI.ReadInt("Порт собеседника (например, 5002): ");
string ipStr = UI.ReadString("IP собеседника (Enter = 127.0.0.1): ", "127.0.0.1");

if (!IPAddress.TryParse(ipStr, out var remoteIp))
{
    UI.PrintError($"Некорректный IP-адрес: {ipStr}");
    return;
}

UdpClient udpClient;
try
{
    udpClient = new UdpClient(localPort);
}
catch (SocketException ex)
{
    UI.PrintError($"Не удалось открыть порт {localPort}: {ex.Message}");
    return;
}

using (udpClient)
using (var cts = new CancellationTokenSource())
{
    var remoteEndPoint = new IPEndPoint(remoteIp, remotePort);

    UI.PrintSystem($"Слушаю порт {localPort}, отправляю на {remoteEndPoint}");
    UI.PrintInfo("Введите сообщение (/exit для выхода):");

    var receiveTask = ReceiveLoopAsync(udpClient, cts.Token);

    while (true)
    {
        string? input = UI.ReadLine("> ");
        if (input is null || input.Trim() == "/exit")
            break;

        if (string.IsNullOrWhiteSpace(input))
            continue;

        byte[] data = Encoding.UTF8.GetBytes(input);
        try
        {
            await udpClient.SendAsync(data, remoteEndPoint);
            UI.PrintSent(input);
        }
        catch (SocketException ex)
        {
            UI.PrintError($"Ошибка отправки: {ex.Message}");
        }
    }

    cts.Cancel();
    await receiveTask;
}

UI.PrintSystem("Выход.");

static async Task ReceiveLoopAsync(UdpClient client, CancellationToken token)
{
    while (!token.IsCancellationRequested)
    {
        try
        {
            var result = await client.ReceiveAsync(token);
            string text = Encoding.UTF8.GetString(result.Buffer);
            UI.PrintIncoming(result.RemoteEndPoint.ToString(), text);
        }
        catch (OperationCanceledException)
        {
            break;
        }
        catch (SocketException ex)
        {
            UI.PrintError($"Ошибка приёма: {ex.Message}");
            break;
        }
    }
}
