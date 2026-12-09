using Kursovaya.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Kursovaya
{
    public static class AchievementManager
    {
        /// <summary>
        /// Метод проверки и выдачи ачивки
        /// </summary>
        /// <param name="type"></param>
        /// <param name="count"></param>
        /// <returns></returns>
        public static Achievement CheckAndGive(string type, int count)
        {
            using (var db = new AppDbContext())
            {
                var user = db.Users.FirstOrDefault();
                if (user == null) return null;
                // 1. Проверяем, есть ли уже такая ачивка у пользователя (чтобы не дублировать)
                string title = "";
                string description = "";

                if (type == "FirstSession" && count >= 1)
                {
                    title = "Первый шаг";
                    description = "Вы провели свою первую сессию!";
                }
                else if (type == "FirstPiece" && count >= 1)
                {
                    title = "Коллекционер";
                    description = "Вы добавили первое произведение в библиотеку!";
                }
                else if (type == "LongSession" && count >= 60) // 60 минут
                {
                    title = "Марафонец";
                    description = "Вы играли больше часа без перерыва!";
                }

                if (string.IsNullOrEmpty(title)) return null;

                // Проверяем, нет ли уже такой ачивки в базе у этого пользователя
                var existing = db.Achievements.FirstOrDefault(a => a.title == title);
                if (existing != null) return null; // Уже есть, не выдаем

                // Создаем новую ачивку
                var newAchievement = new Achievement
                {
                    title = title,
                    description = description
                };

                db.Achievements.Add(newAchievement);
                db.SaveChanges();

                // Привязываем к пользователю (обновляем его achievementId)
                user.achievementId = newAchievement.achievementId;
                db.SaveChanges();

                return newAchievement; // Возвращаем, чтобы показать сообщение
            }
        }
    }
}
        