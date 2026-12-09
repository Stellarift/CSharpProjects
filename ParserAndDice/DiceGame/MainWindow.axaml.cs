using Avalonia.Controls;
using Avalonia.Interactivity;
using System;
using System.Threading.Tasks;

namespace DiceGame
{
    public partial class MainWindow : Window
    {
        private RandomOrgService _randomService = new RandomOrgService();
        private Random _fallbackRandom = new Random(); // Если API не ответит, используем локальный рандом

        public MainWindow()
        {
            InitializeComponent();
        }

        private async void BtnRoll_Click(object? sender, RoutedEventArgs e)
        {
            BtnRoll.IsEnabled = false;
            TxtLog.Text += "Бросаем кости...\n";
            
            // Получаем значения
            int dice1, dice2;
            try
            {
                dice1 = await _randomService.RollDiceAsync();
                dice2 = await _randomService.RollDiceAsync();
            }
            catch (Exception ex)
            {
                TxtLog.Text += $"[Ошибка API: {ex.Message}] Используем локальный рандом\n";
                dice1 = _fallbackRandom.Next(1, 7);
                dice2 = _fallbackRandom.Next(1, 7);
            }

            // Анимация (Задание 2) - просто быстро меняем цифры
            for (int i = 0; i < 10; i++)
            {
                TxtDice1.Text = _fallbackRandom.Next(1, 7).ToString();
                TxtDice2.Text = _fallbackRandom.Next(1, 7).ToString();
                await Task.Delay(50);
            }

            // Финальный результат
            TxtDice1.Text = dice1.ToString();
            TxtDice2.Text = dice2.ToString();

            int total = dice1 + dice2;
            TxtLog.Text += $"Выпало: {dice1} и {dice2}. Сумма: {total}\n";
            
            if (CmbMode.SelectedIndex == 1) // Человек - Компьютер
            {
                int computerTotal;
                try
                {
                    computerTotal = await _randomService.RollDiceAsync() + await _randomService.RollDiceAsync();
                }
                catch
                {
                    computerTotal = _fallbackRandom.Next(2, 13);
                }
                
                TxtLog.Text += $"Компьютер выбросил: {computerTotal}\n";
                if (total > computerTotal) TxtLog.Text += "Вы победили!\n";
                else if (total < computerTotal) TxtLog.Text += "Компьютер победил!\n";
                else TxtLog.Text += "Ничья!\n";
            }
            
            TxtLog.Text += "---\n";
            BtnRoll.IsEnabled = true;
        }
    }
}