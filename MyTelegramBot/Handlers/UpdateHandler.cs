using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;
using MyTelegramBot.Services;
using MyTelegramBot.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MyTelegramBot.Handlers
{
    public class UpdateHandler
    {
        public static async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken cancellationToken)
        {
            if (update.Type == UpdateType.Message && update.Message?.Text != null)
            {
                await HandleMessageAsync(botClient, update.Message, cancellationToken);
                return;
            }

            if (update.Type == UpdateType.CallbackQuery && update.CallbackQuery != null)
            {
                await HandleCallbackQueryAsync(botClient, update.CallbackQuery, cancellationToken);
                return;
            }
        }

        private static async Task HandleMessageAsync(ITelegramBotClient botClient, Message message, CancellationToken cancellationToken)
        {
            var chatId = message.Chat.Id;
            var text = message.Text;

            Console.WriteLine($"Отримано повідомлення: '{text}' від {chatId}");

            var mainMenu = new ReplyKeyboardMarkup(new[]
            {
                new[] { new KeyboardButton("🔍 Як шукати?"), new KeyboardButton("❤️ Моє улюблене") }
            })
            {
                ResizeKeyboard = true
            };

            if (text == "/start")
            {
                using (var db = new BotDbContext())
                {
                    if (!db.Users.Any(u => u.ChatId == chatId))
                    {
                        db.Users.Add(new Models.User { ChatId = chatId, Username = message.Chat.Username });
                        await db.SaveChangesAsync(cancellationToken);
                    }
                }

                await botClient.SendTextMessageAsync(
                    chatId: chatId,
                    text: "Привіт! Я бот для пошуку картинок. Напиши мені будь-яке слово, і я знайду фото!",
                    replyMarkup: mainMenu,
                    cancellationToken: cancellationToken);
                return;
            }

            if (text == "🔍 Як шукати?")
            {
                await botClient.SendTextMessageAsync(
                    chatId: chatId,
                    text: "Просто напиши мені будь-яке слово.",
                    parseMode: ParseMode.Markdown,
                    replyMarkup: mainMenu,
                    cancellationToken: cancellationToken);
                return;
            }

            if (text == "❤️ Моє улюблене")
            {
                using (var db = new BotDbContext())
                {
                    var userFavorites = db.Favorites.Where(f => f.ChatId == chatId).ToList();

                    if (userFavorites.Count == 0)
                    {
                        await botClient.SendTextMessageAsync(
                            chatId: chatId,
                            text: "Твій список улюбленого порожній 🌟 Натискай сердечко під фотографіями!",
                            replyMarkup: mainMenu,
                            cancellationToken: cancellationToken);
                    }
                    else
                    {
                        string listText = "❤️ Твої збережені фотографії:\n\n";
                        var actionButtons = new List<InlineKeyboardButton[]>();

                        for (int i = 0; i < userFavorites.Count; i++)
                        {
                            var fav = userFavorites[i];
                            int displayIndex = i + 1;

                            listText += $"{displayIndex}. Запит: *{fav.Query}* (ID: `{fav.PhotoId}`)\n";

                            actionButtons.Add(new[]
                            {
                                InlineKeyboardButton.WithCallbackData($"👁️ Дивитись #{displayIndex}", $"view_{fav.Id}_{fav.PhotoId}"),
                                InlineKeyboardButton.WithCallbackData($"❌ Видалити #{displayIndex}", $"del_{fav.Id}")
                            });
                        }

                        var inlineKeyboard = new InlineKeyboardMarkup(actionButtons);

                        await botClient.SendTextMessageAsync(
                            chatId: chatId,
                            text: listText,
                            parseMode: ParseMode.Markdown,
                            replyMarkup: inlineKeyboard,
                            cancellationToken: cancellationToken);
                    }
                }
                return;
            }

            var unsplashService = new UnsplashService();
            var photo = await unsplashService.SearchPhotoAsync(text);

            if (photo == null)
            {
                await botClient.SendTextMessageAsync(chatId, $"За запитом '{text}' нічого не знайдено 😢", replyMarkup: mainMenu, cancellationToken: cancellationToken);
                return;
            }

            var inlineKeyboardMain = new InlineKeyboardMarkup(new[]
            {
                new [] { InlineKeyboardButton.WithCallbackData("❤️ Додати в улюблене", $"fav_{photo.Id}_{text}") },
                new [] { InlineKeyboardButton.WithCallbackData("🔄 Інше фото по цьому запиту", $"next_{text}") },
                new [] { InlineKeyboardButton.WithCallbackData("📸 Більше робіт автора", $"author_{photo.User.Username}") },
                new [] { InlineKeyboardButton.WithCallbackData("📥 Завантажити оригінал (HD)", $"hd_{photo.Id}") }
            });

            await botClient.SendPhotoAsync(
                chatId: chatId,
                photo: InputFile.FromUri(photo.Urls.Regular),
                caption: $"📸 Знайдено за запитом: {text}\n👤 Автор: {photo.User.Username}",
                replyMarkup: inlineKeyboardMain,
                cancellationToken: cancellationToken);
        }

        private static async Task HandleCallbackQueryAsync(ITelegramBotClient botClient, CallbackQuery callbackQuery, CancellationToken cancellationToken)
        {
            var chatId = callbackQuery.Message!.Chat.Id;
            var data = callbackQuery.Data;

            await botClient.AnswerCallbackQueryAsync(callbackQuery.Id, cancellationToken: cancellationToken);

            var unsplash = new UnsplashService();

            if (data != null && data.StartsWith("fav_"))
            {
                var parts = data.Split('_', 3);
                if (parts.Length == 3)
                {
                    var photoId = parts[1];
                    var query = parts[2];

                    using (var db = new BotDbContext())
                    {
                        if (!db.Favorites.Any(f => f.ChatId == chatId && f.PhotoId == photoId))
                        {
                            db.Favorites.Add(new FavoritePhoto
                            {
                                ChatId = chatId,
                                PhotoId = photoId,
                                Url = "saved_from_bot",
                                Query = query
                            });
                            await db.SaveChangesAsync(cancellationToken);
                            await botClient.SendTextMessageAsync(chatId, $"✅ Фото за запитом '{query}' успішно додано в улюблене!", cancellationToken: cancellationToken);
                        }
                        else
                        {
                            await botClient.SendTextMessageAsync(chatId, "⚠️ Це photo вже є у твоєму улюбленому!", cancellationToken: cancellationToken);
                        }
                    }
                }
            }
            else if (data != null && data.StartsWith("view_"))
            {
                var parts = data.Split('_', 3);

                if (parts.Length == 3)
                {
                    var favId = parts[1];
                    var photoId = parts[2];

                    var photo = await unsplash.GetPhotoDetailsAsync(photoId);

                    if (photo != null)
                    {
                        var savedPhotoMenu = new InlineKeyboardMarkup(new[]
                        {
                            new [] { InlineKeyboardButton.WithCallbackData("📥 Завантажити оригінал (HD)", $"hd_{photo.Id}") },
                            new [] { InlineKeyboardButton.WithCallbackData("🔍 Переглянути схожі фото", $"similar_{photo.Id}") },
                            new [] { InlineKeyboardButton.WithCallbackData("📸 Інші фото автора", $"author_{photo.User.Username}") },
                            new [] { InlineKeyboardButton.WithCallbackData("❌ Видалити з улюбленого", $"del_{favId}") } // <--- НОВА КНОПКА!
                        });

                        await botClient.SendPhotoAsync(
                            chatId: chatId,
                            photo: InputFile.FromUri(photo.Urls.Regular),
                            caption: $"❤️ Твоє улюблене фото\n👤 Автор: {photo.User.Username}",
                            replyMarkup: savedPhotoMenu,
                            cancellationToken: cancellationToken);
                    }
                    else
                    {
                        await botClient.SendTextMessageAsync(chatId, "Не вдалося завантажити фото з серверів Unsplash 😢", cancellationToken: cancellationToken);
                    }
                }
            }
            else if (data != null && data.StartsWith("similar_"))
            {
                var photoId = data.Substring(8);
                var relatedPhotos = await unsplash.GetRelatedPhotosAsync(photoId);

                if (relatedPhotos != null && relatedPhotos.Count > 0)
                {
                    await botClient.SendTextMessageAsync(chatId, "🔍 Ось кілька схожих фотографій за стилістикою:", cancellationToken: cancellationToken);

                    foreach (var p in relatedPhotos)
                    {
                        var relatedMenu = new InlineKeyboardMarkup(new[]
                        {
                            new [] { InlineKeyboardButton.WithCallbackData("❤️ Додати в улюблене", $"fav_{p.Id}_Similar-Photo") },
                            new [] { InlineKeyboardButton.WithCallbackData("📥 Завантажити оригінал (HD)", $"hd_{p.Id}") }
                        });

                        await botClient.SendPhotoAsync(
                            chatId: chatId,
                            photo: InputFile.FromUri(p.Urls.Regular),
                            replyMarkup: relatedMenu,
                            cancellationToken: cancellationToken);
                    }
                }
                else
                {
                    await botClient.SendTextMessageAsync(chatId, "Не вдалося знайти схожі зображення 😢", cancellationToken: cancellationToken);
                }
            }
            else if (data != null && data.StartsWith("del_"))
            {
                var favId = int.Parse(data.Substring(4));

                using (var db = new BotDbContext())
                {
                    var itemToRemove = db.Favorites.FirstOrDefault(f => f.Id == favId && f.ChatId == chatId);

                    if (itemToRemove != null)
                    {
                        db.Favorites.Remove(itemToRemove);
                        await db.SaveChangesAsync(cancellationToken);

                        await botClient.SendTextMessageAsync(
                            chatId: chatId,
                            text: $"❌ Фото за запитом '{itemToRemove.Query}' видалено з твоїх улюблених!",
                            cancellationToken: cancellationToken);
                    }
                }
            }
            else if (data != null && data.StartsWith("next_"))
            {
                var query = data.Substring(5);
                var photo = await unsplash.GetRandomPhotoAsync(query);

                if (photo != null)
                {
                    var inlineKeyboard = new InlineKeyboardMarkup(new[]
                    {
                        new [] { InlineKeyboardButton.WithCallbackData("❤️ Додати в улюблене", $"fav_{photo.Id}_{query}") },
                        new [] { InlineKeyboardButton.WithCallbackData("🔄 Ще одне фото", $"next_{query}") },
                        new [] { InlineKeyboardButton.WithCallbackData("📸 Більше робіт автора", $"author_{photo.User.Username}") },
                        new [] { InlineKeyboardButton.WithCallbackData("📥 Завантажити оригінал (HD)", $"hd_{photo.Id}") }
                    });

                    await botClient.SendPhotoAsync(
                        chatId: chatId,
                        photo: InputFile.FromUri(photo.Urls.Regular),
                        caption: $"🎲 Випадкове фото за запитом: {query}\n👤 Автор: {photo.User.Username}",
                        replyMarkup: inlineKeyboard,
                        cancellationToken: cancellationToken);
                }
            }
            else if (data != null && data.StartsWith("author_"))
            {
                var username = data.Substring(7);
                var photos = await unsplash.GetUserPhotosAsync(username);

                if (photos != null && photos.Count > 0)
                {
                    await botClient.SendTextMessageAsync(chatId, $"📸 Останні роботи автора {username}:", cancellationToken: cancellationToken);

                    foreach (var p in photos)
                    {
                        var authorPhotoMenu = new InlineKeyboardMarkup(new[]
                        {
                            new [] { InlineKeyboardButton.WithCallbackData("❤️ Додати в улюблене", $"fav_{p.Id}_Author-{username}") },
                            new [] { InlineKeyboardButton.WithCallbackData("📥 Завантажити оригінал (HD)", $"hd_{p.Id}") }
                        });

                        await botClient.SendPhotoAsync(
                            chatId: chatId,
                            photo: InputFile.FromUri(p.Urls.Regular),
                            replyMarkup: authorPhotoMenu,
                            cancellationToken: cancellationToken);
                    }
                }
            }
            else if (data != null && data.StartsWith("hd_"))
            {
                var photoId = data.Substring(3);
                var photoDetails = await unsplash.GetPhotoDetailsAsync(photoId);

                if (photoDetails != null)
                {
                    await botClient.SendTextMessageAsync(
                        chatId: chatId,
                        text: $"📥 Оригінал у найвищій якості:\n\n🔗 [Клацнить сюди, щоб завантажити HD]({photoDetails.Urls.Full})",
                        parseMode: ParseMode.Markdown,
                        cancellationToken: cancellationToken);
                }
            }
        }

        public static Task HandleErrorAsync(ITelegramBotClient botClient, Exception exception, CancellationToken cancellationToken)
        {
            var ErrorMessage = exception switch
            {
                ApiRequestException apiRequestException => $"Помилка Telegram API:\n{apiRequestException.ErrorCode}\n{apiRequestException.Message}",
                _ => exception.ToString()
            };

            Console.WriteLine(ErrorMessage);
            return Task.CompletedTask;
        }
    }
}