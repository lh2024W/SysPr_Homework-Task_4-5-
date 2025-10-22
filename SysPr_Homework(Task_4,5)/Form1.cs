using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SysPr_Homework_Task_4_5_
{
    public partial class Form1 : Form
    {
        private CancellationTokenSource cts;
        public Form1()
        {
            InitializeComponent();
        }

        private void btnBrowseSource_Click(object sender, EventArgs e)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                if (dialog.ShowDialog() == DialogResult.OK)
                    txtSource.Text = dialog.SelectedPath;
            }
        }

        private void btnBrowseTarget_Click(object sender, EventArgs e)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                if (dialog.ShowDialog() == DialogResult.OK)
                    txtTarget.Text = dialog.SelectedPath;
            }
        }

        private async void btnStart_Click(object sender, EventArgs e)
        {
            string source = txtSource.Text;
            string target = txtTarget.Text;

            if (!Directory.Exists(source) || !Directory.Exists(target))
            {
                MessageBox.Show(this, "Укажите правильные пути к папкам!");
                return;
            }

            cts = new CancellationTokenSource();
            btnStart.Enabled = false;
            btnStop.Enabled = true;

            try
            {
                await Task.Run(() => MoveOriginalFiles(source, target, cts.Token));
                MessageBox.Show(this, "Перенос завершён!");
            }
            catch (OperationCanceledException)
            {
                MessageBox.Show(this, "Операция отменена!");
            }
            finally
            {
                btnStart.Enabled = true;
                btnStop.Enabled = false;
            }
        }

        private void btnStop_Click(object sender, EventArgs e)
        {
            cts?.Cancel();
        }

        private void MoveOriginalFiles(string source, string target, CancellationToken token)
        {
            var files = Directory.GetFiles(source);
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int moved = 0;

            var log = new List<string>();
            log.Add($"Дата: {DateTime.Now}");
            log.Add($"Источник: {source}");
            log.Add($"Приемник: {target}");
            log.Add("");
            log.Add("Перенесенные файлы:");

            foreach (var file in files)
            {
                token.ThrowIfCancellationRequested();

                string name = Path.GetFileName(file);

                if (!seen.Contains(name))
                {
                    seen.Add(name);

                    // 1) ПОДБИРАЕМ свободное имя в приёмнике ДО перемещения
                    string dest = Path.Combine(target, name);
                    int i = 1;
                    if (File.Exists(dest))
                    {
                        string baseName = Path.GetFileNameWithoutExtension(name);
                        string ext = Path.GetExtension(name);
                        while (File.Exists(dest))
                        {
                            dest = Path.Combine(target, $"{baseName} ({i++}){ext}");
                        }
                        log.Add($"- {name} → {Path.GetFileName(dest)} (переименовано из-за конфликта)");
                    }
                    else
                    {
                        log.Add($"- {name}");
                    }

                    File.Move(file, dest);
                    moved++;
                }
                else
                {
                    // это дубликат — пропускаем
                    log.Add($"(пропущено) {name}");
                }
            }

            log.Add("");
            log.Add($"Всего перенесено: {moved}");
            log.Add($"Всего пропущено: {files.Length - moved}");

            string logPath = Path.Combine(target, "report.txt");
            File.WriteAllLines(logPath, log);
        }

    }
}
