using MyTelegramBot.Services;
using MyTelegramBot.Handlers;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types.Enums;

Console.OutputEncoding = System.Text.Encoding.UTF8;

Console.WriteLine("Запуск бота");

using (var db = new BotDbContext())
{
    db.Database.EnsureCreated();
    Console.WriteLine("База даних готова");
}

string botToken = "8602849418:AAE2eLDRvlZlxDrJKEtZHY8Mm37VO4G9aqM";
var botClient = new TelegramBotClient(botToken);

var receiverOptions = new ReceiverOptions
{
    AllowedUpdates = []
};

botClient.StartReceiving(
    updateHandler: UpdateHandler.HandleUpdateAsync,
    pollingErrorHandler: UpdateHandler.HandleErrorAsync,
    receiverOptions: receiverOptions,
    cancellationToken: CancellationToken.None
);

var me = await botClient.GetMeAsync();
Console.WriteLine($"Бот @{me.Username} успішно запущений");
Console.ReadLine();