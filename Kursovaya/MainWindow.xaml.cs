using Kursovaya.Entities;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace Kursovaya
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private AppDbContext db;
        private User _currentUser;


        public MainWindow()
        {
            InitializeComponent();

            db = new AppDbContext();

            // db.Database.EnsureDeleted();
            db.Database.EnsureCreated();// Инициализация бд
            LoadPieces();
            LoadSessions();
            LoadProfile();


        }
        private AudioAnalyzer _analyzer;
        private ITuningStrategy _currentStrategy;
        private bool _isTunerRunning = false;


        /// <summary>
        /// Логика кнопки создания новой сессии
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnOpenNewSession_Click(object sender, RoutedEventArgs e)
        {
            NewSessionWindow sessionWin = new NewSessionWindow();
            sessionWin.Owner = this;
            sessionWin.ShowDialog();
            LoadSessions();
        }



        /// <summary>
        /// Логика кнопки добавления произвеения
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void AddPieceBtn_Click(object sender, RoutedEventArgs e)
        {
            AddPieceWindow addWin = new AddPieceWindow();
            addWin.ShowDialog();
            LoadPieces();
        }


        /// <summary>
        /// Метод подгружения произведения
        /// </summary>
        public void LoadPieces()
        {
            // Очищаем панель перед загрузкой (чтобы не дублировались)
            PiecesPanel.Children.Clear();

            // Получаем данные через Фасад
            DataFacade facade = new DataFacade();
            var pieces = facade.GetAllPieces();

            foreach (var piece in pieces)
            {
                // Создаем контейнер для одной плитки
                Border card = new Border
                {
                    Width = 180,
                    Margin = new Thickness(0, 0, 20, 20),
                    Background = System.Windows.Media.Brushes.White,
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(10)
                };

                // Внутренний StackPanel для содержимого
                StackPanel stack = new StackPanel();

                // 1. Картинка (если есть)
                Image img = new Image
                {
                    Height = 140,
                    Margin = new Thickness(0, 0, 0, 10),
                    Stretch = System.Windows.Media.Stretch.UniformToFill
                };

                if (!string.IsNullOrEmpty(piece.coverUrl))
                {
                    try
                    {
                        BitmapImage bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.UriSource = new System.Uri(piece.coverUrl, System.UriKind.Absolute);
                        bitmap.EndInit();
                        img.Source = bitmap;
                    }
                    catch { /* Если картинка не загрузилась, просто оставляем пустой */ }
                }


                // 2. Название
                TextBlock lblTitle = new TextBlock
                {
                    Text = piece.title,
                    FontSize = 14,
                    FontWeight = FontWeights.Bold,
                    Foreground = System.Windows.Media.Brushes.Black,
                    TextTrimming = TextTrimming.CharacterEllipsis
                };

                // 3. Композитор
                TextBlock lblComposer = new TextBlock
                {
                    Text = piece.Composer,
                    FontSize = 12,
                    Foreground = System.Windows.Media.Brushes.Gray,
                    Margin = new Thickness(0, 2, 0, 0)
                };

                // Собираем плитку
                stack.Children.Add(img);
                stack.Children.Add(lblTitle);
                stack.Children.Add(lblComposer);

                card.Child = stack;
                PiecesPanel.Children.Add(card);
            }
        }
        /// <summary>
        /// Метод подгрузки списка сессий
        /// </summary>
        public void LoadSessions()
        {
            // Очищаем панель перед загрузкой
            SessionsList.Children.Clear();

            DataFacade facade = new DataFacade();
            var sessions = facade.GetAllSessionsWithPieces();

            if (sessions.Count == 0)
            {
                TextBlock emptyText = new TextBlock
                {
                    Text = "У вас пока нет сыгранных сессий. Начните новую!",
                    Foreground = System.Windows.Media.Brushes.Gray,
                    FontSize = 14,
                    Margin = new Thickness(10)
                };
                SessionsList.Children.Add(emptyText);
                return;
            }

            foreach (var session in sessions)
            {
                // Карточка сессии
                Border card = new Border
                {
                    Background = System.Windows.Media.Brushes.White,
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(20),
                    Margin = new Thickness(0, 0, 0, 15)
                };

                Grid grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                // Левая часть: Название, время, оценка
                StackPanel leftPanel = new StackPanel();
                leftPanel.VerticalAlignment = VerticalAlignment.Center;

                // Название произведения (берем из связанного Piece)
                TextBlock lblTitle = new TextBlock
                {
                    Text = session.Piece?.title ?? "Неизвестное произведение",
                    FontSize = 16,
                    FontWeight = FontWeights.Bold,
                    Foreground = System.Windows.Media.Brushes.Black
                };

                // Дата и время
                string dateStr = session.StartTime.ToString("dd.MM.yyyy • HH:mm") + " - " + session.EndTime.ToString("HH:mm");
                string infoStr = $"{dateStr}   |   Оценка: {session.selfrate}/10";

                TextBlock lblInfo = new TextBlock
                {
                    Text = infoStr,
                    FontSize = 13,
                    Foreground = System.Windows.Media.Brushes.Gray,
                    Margin = new Thickness(0, 8, 0, 0)
                };

                leftPanel.Children.Add(lblTitle);
                leftPanel.Children.Add(lblInfo);
                Grid.SetColumn(leftPanel, 0);

                // Правая часть: Длительность
                TimeSpan duration = session.EndTime - session.StartTime;
                TextBlock lblDuration = new TextBlock
                {
                    Text = duration.ToString(@"hh\:mm\:ss"),
                    FontSize = 16,
                    FontWeight = FontWeights.Bold,
                    Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(79, 70, 229)), // Фиолетовый #4F46E5
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(20, 0, 0, 0)
                };
                Grid.SetColumn(lblDuration, 1);

                grid.Children.Add(leftPanel);
                grid.Children.Add(lblDuration);

                card.Child = grid;
                SessionsList.Children.Add(card);
            }
        }
        /// <summary>
        /// Метод загрузки тюнера
        /// </summary>
        private void LoadTunerInstruments()
        {
            // Создаем список стратегий
            var strategies = new List<ITuningStrategy>
    {
            new GetTuningStrategy(),

    };


        }

        /// <summary>
        /// логика кнопки начала работы тюнера
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>

        private void btnStartTuner_Click(object sender, RoutedEventArgs e)
        {
            if (!_isTunerRunning)
            {
                // Старт
                if (_currentStrategy == null) _currentStrategy = new GetTuningStrategy();

                _analyzer = new AudioAnalyzer();
                _analyzer.FrequencyDetected += OnFrequencyDetected;
                _analyzer.Start();

                _isTunerRunning = true;
                btnStartTuner.Content = "⏹ Стоп";
                btnStartTuner.Background = System.Windows.Media.Brushes.IndianRed;
                lblTuningStatus.Text = "Слушаю...";
            }
            else
            {
                // Стоп
                _analyzer.Stop();
                _isTunerRunning = false;
                btnStartTuner.Content = "▶ Старт";
                btnStartTuner.Background = System.Windows.Media.Brushes.SeaGreen;
                lblCurrentNote.Text = "--";
                lblFrequency.Text = "0.0 Гц";
                lblTuningStatus.Text = "Нажмите 'Старт'";
            }
        }

        // Обработка найденной частоты
        private readonly Queue<double> _recentFrequencies = new Queue<double>();
        private const int SmoothingWindow = 4;

        /// <summary>
        /// Метод получения диапазона
        /// </summary>
        /// <param name="frequency"></param>
        private void OnFrequencyDetected(double frequency)
        {
            Dispatcher.Invoke(() =>
            {
                if (!_isTunerRunning)
                    return;

                // Тишина или сигнал вне диапазона
                if (frequency <= 0)
                {
                    _recentFrequencies.Clear();
                    lblCurrentNote.Text = "--";
                    lblFrequency.Text = "0.0 Гц";
                    lblTuningStatus.Text = "Сыграйте струну...";
                    lblTuningStatus.Foreground = System.Windows.Media.Brushes.Gray;
                    return;
                }

                _recentFrequencies.Enqueue(frequency);
                while (_recentFrequencies.Count > SmoothingWindow)
                    _recentFrequencies.Dequeue();

                double smoothedFreq = _recentFrequencies.Average();
                lblFrequency.Text = $"{smoothedFreq:F1} Гц";

                var targetNotes = _currentStrategy.GetTargetNotes();
                string closestNote = null;
                double closestFreq = 0;
                double minCentsDiff = double.MaxValue;

                // Сравниваем по разнице в центах (музыкально точнее, чем разница в Гц)
                foreach (var note in targetNotes)
                {
                    double centsDiff = Math.Abs(1200.0 * Math.Log2(smoothedFreq / note.Value));
                    if (centsDiff < minCentsDiff)
                    {
                        minCentsDiff = centsDiff;
                        closestNote = note.Key;
                        closestFreq = note.Value;
                    }
                }

                if (closestNote != null)
                {
                    lblCurrentNote.Text = closestNote;
                    double cents = 1200.0 * Math.Log2(smoothedFreq / closestFreq);

                    if (Math.Abs(cents) < 5.0)
                    {
                        lblTuningStatus.Text = "✅ Идеально!";
                        lblTuningStatus.Foreground = System.Windows.Media.Brushes.Green;
                    }
                    else if (cents > 0)
                    {
                        lblTuningStatus.Text = $"➡ Выше ({cents:+0.0;-0.0;0.0} ц.)";
                        lblTuningStatus.Foreground = System.Windows.Media.Brushes.Orange;
                    }
                    else
                    {
                        lblTuningStatus.Text = $"⬅ Ниже ({cents:+0.0;-0.0;0.0} ц.)";
                        lblTuningStatus.Foreground = System.Windows.Media.Brushes.Orange;
                    }
                }
            });
        }



        /// <summary>
        /// Загрузка данных профиля при старте
        /// </summary>
        private void LoadProfile()
        {
            using (var db = new AppDbContext())
            {
                // Берем первого пользователя (так как авторизации пока нет)
                _currentUser = db.Users.FirstOrDefault();

                if (_currentUser != null)
                {
                    txtUsername.Text = _currentUser.username;
                    txtEmail.Text = _currentUser.email;

                }
            }
            LoadAchievements();
        }


        /// <summary>
        /// логика кнопки редактирования профиля
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnEditProfile_Click(object sender, RoutedEventArgs e)
        {
            // Разрешаем редактирование
            txtUsername.IsReadOnly = false;
            txtEmail.IsReadOnly = false;


            // Меняем фон на белый, чтобы было видно, что можно писать
            var whiteBrush = System.Windows.Media.Brushes.White;
            txtUsername.Background = whiteBrush;
            txtEmail.Background = whiteBrush;


            // Показываем кнопку "Сохранить", прячем карандаш
            btnSaveProfile.Visibility = Visibility.Visible;
            btnEditProfile.Visibility = Visibility.Collapsed;
        }

        /// <summary>
        /// Логика Сохранения изменений
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnSaveProfile_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtUsername.Text)) //пароль убран для того , чтобы его нельзя было изменить
            {
                MessageBox.Show("Имя не может быть пустым.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var db = new AppDbContext())
                {
                    var user = db.Users.FirstOrDefault();
                    if (user != null)
                    {
                        user.username = txtUsername.Text.Trim();
                        user.email = txtEmail.Text.Trim();

                        db.SaveChanges();
                    }
                }

                // Возвращаем в режим чтения
                txtUsername.IsReadOnly = true;
                txtEmail.IsReadOnly = true;


                // Серый фон
                var grayBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(243, 244, 246));
                txtUsername.Background = grayBrush;
                txtEmail.Background = grayBrush;

                btnSaveProfile.Visibility = Visibility.Collapsed;
                btnEditProfile.Visibility = Visibility.Visible;

                MessageBox.Show("Профиль успешно обновлен!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        /// <summary>
        /// Метод подгрузки достижений
        /// </summary>
        private void LoadAchievements()
        {
            AchievementsList.Children.Clear();

            using (var db = new AppDbContext())
            {
                var achievements = db.Achievements.ToList();

                if (achievements.Count == 0)
                {
                    TextBlock emptyText = new TextBlock
                    {
                        Text = "Пока нет достижений. Играйте чаще!",
                        Foreground = System.Windows.Media.Brushes.Gray,
                        FontSize = 14
                    };
                    AchievementsList.Children.Add(emptyText);
                    return;
                }

                foreach (var ach in achievements)
                {
                    // Карточка ачивки
                    Border card = new Border
                    {
                        Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(243, 244, 246)), // Светло-серый
                        CornerRadius = new CornerRadius(8),
                        Padding = new Thickness(10),
                        Margin = new Thickness(0, 0, 0, 10)
                    };

                    StackPanel stack = new StackPanel();
                    TextBlock lblTitle = new TextBlock
                    {
                        Text = $"🏆 {ach.title}",
                        FontWeight = System.Windows.FontWeights.Bold,
                        FontSize = 14,
                        Foreground = System.Windows.Media.Brushes.Black
                    };
                    TextBlock lblDesc = new TextBlock
                    {
                        Text = ach.description,
                        FontSize = 12,
                        Foreground = System.Windows.Media.Brushes.Gray,
                        Margin = new Thickness(0, 5, 0, 0)
                    };

                    stack.Children.Add(lblTitle);
                    stack.Children.Add(lblDesc);
                    card.Child = stack;
                    AchievementsList.Children.Add(card);
                }
            }
        }



    }
}


