using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using TextCompressor.Compression;
using TextCompressor.Services;

namespace TextCompressor.UI
{
    // Ventana principal de la aplicación
    public class MainForm : Form
    {
        // Controles de la interfaz
        private ComboBox comboAlgorithm;
        private Button buttonAddFiles;
        private Button buttonClearFiles;
        private ListBox listFiles;
        private Button buttonCompress;
        private Button buttonDecompress;
        private Label labelTime;
        private Label labelMemory;
        private Label labelRatio;
        private TextBox textLog;

        public MainForm()
        {
            Text = "Compresor de texto (.myzip)";
            Width = 820;
            Height = 620;
            StartPosition = FormStartPosition.CenterScreen;

            CreateControls();
        }

        private void CreateControls()
        {
            comboAlgorithm = new ComboBox
            {
                Left = 20,
                Top = 20,
                Width = 200,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            comboAlgorithm.Items.Add("Huffman");
            comboAlgorithm.Items.Add("LZ77");
            comboAlgorithm.Items.Add("LZ78");
            comboAlgorithm.SelectedIndex = 0;

            buttonAddFiles = new Button
            {
                Left = 240,
                Top = 20,
                Width = 150,
                Text = "Agregar archivos..."
            };
            buttonAddFiles.Click += OnAddFilesClicked;

            buttonClearFiles = new Button
            {
                Left = 400,
                Top = 20,
                Width = 150,
                Text = "Limpiar lista"
            };
            buttonClearFiles.Click += (_, _) => listFiles.Items.Clear();

            listFiles = new ListBox
            {
                Left = 20,
                Top = 60,
                Width = 530,
                Height = 220
            };

            buttonCompress = new Button
            {
                Left = 570,
                Top = 60,
                Width = 200,
                Text = "Comprimir a .myzip"
            };
            buttonCompress.Click += OnCompressClicked;

            buttonDecompress = new Button
            {
                Left = 570,
                Top = 100,
                Width = 200,
                Text = "Descomprimir .myzip"
            };
            buttonDecompress.Click += OnDecompressClicked;

            labelTime = new Label
            {
                Left = 20,
                Top = 300,
                Width = 400,
                Text = "Tiempo: -"
            };

            labelMemory = new Label
            {
                Left = 20,
                Top = 330,
                Width = 400,
                Text = "Memoria: -"
            };

            labelRatio = new Label
            {
                Left = 20,
                Top = 360,
                Width = 400,
                Text = "Tasa de compresión: -"
            };

            textLog = new TextBox
            {
                Left = 20,
                Top = 400,
                Width = 750,
                Height = 160,
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                ReadOnly = true
            };

            Controls.Add(comboAlgorithm);
            Controls.Add(buttonAddFiles);
            Controls.Add(buttonClearFiles);
            Controls.Add(listFiles);
            Controls.Add(buttonCompress);
            Controls.Add(buttonDecompress);
            Controls.Add(labelTime);
            Controls.Add(labelMemory);
            Controls.Add(labelRatio);
            Controls.Add(textLog);
        }

        // ------------------- EVENTOS -------------------

        private void OnAddFilesClicked(object? sender, EventArgs e)
        {
            using var fileDialog = new OpenFileDialog
            {
                Filter = "Archivos de texto (*.txt)|*.txt|Todos los archivos (*.*)|*.*",
                Multiselect = true
            };

            if (fileDialog.ShowDialog(this) != DialogResult.OK)
                return;

            foreach (var filePath in fileDialog.FileNames)
            {
                listFiles.Items.Add(filePath);
            }
        }

        private void OnCompressClicked(object? sender, EventArgs e)
        {
            if (listFiles.Items.Count == 0)
            {
                MessageBox.Show(
                    this,
                    "Agrega al menos un archivo para comprimir.",
                    "Información",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                return;
            }

            using var saveDialog = new SaveFileDialog
            {
                Filter = "Archivo MyZip (*.myzip)|*.myzip",
                DefaultExt = "myzip",
                FileName = "archivo.myzip"
            };

            if (saveDialog.ShowDialog(this) != DialogResult.OK)
                return;

            var filePaths = GetSelectedFiles();
            var selectedAlgorithm = GetSelectedAlgorithm();

            try
            {
                var stats = CompressorService.CompressFiles(
                    filePaths,
                    selectedAlgorithm,
                    saveDialog.FileName);

                ShowStats(stats);
                LogMessage($"Comprimidos {filePaths.Count} archivo(s) usando {selectedAlgorithm}. " +
                           $"Salida: {saveDialog.FileName}");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Error al comprimir", MessageBoxButtons.OK, MessageBoxIcon.Error);
                LogMessage("ERROR al comprimir: " + ex);
            }
        }

        private void OnDecompressClicked(object? sender, EventArgs e)
        {
            using var fileDialog = new OpenFileDialog
            {
                Filter = "Archivo MyZip (*.myzip)|*.myzip"
            };

            if (fileDialog.ShowDialog(this) != DialogResult.OK)
                return;

            using var folderDialog = new FolderBrowserDialog
            {
                Description = "Elige la carpeta donde se guardarán los archivos descomprimidos"
            };

            if (folderDialog.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                var stats = CompressorService.DecompressArchive(
                    fileDialog.FileName,
                    folderDialog.SelectedPath);

                ShowStats(stats);
                LogMessage($"Descomprimido {fileDialog.FileName} en {folderDialog.SelectedPath}");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Error al descomprimir", MessageBoxButtons.OK, MessageBoxIcon.Error);
                LogMessage("ERROR al descomprimir: " + ex);
            }
        }

        // ------------------- MÉTODOS AUXILIARES -------------------

        private List<string> GetSelectedFiles()
        {
            var result = new List<string>();

            foreach (var item in listFiles.Items)
            {
                if (item is string path && File.Exists(path))
                {
                    result.Add(path);
                }
            }

            return result;
        }

        private CompressionAlgorithmType GetSelectedAlgorithm()
        {
            var text = comboAlgorithm.SelectedItem?.ToString() ?? "Huffman";

            return text switch
            {
                "Huffman" => CompressionAlgorithmType.Huffman,
                "LZ77" => CompressionAlgorithmType.LZ77,
                "LZ78" => CompressionAlgorithmType.LZ78,
                _ => CompressionAlgorithmType.Huffman
            };
        }

        private void ShowStats(CompressionStats stats)
        {
            labelTime.Text = $"Tiempo: {stats.Duration.TotalMilliseconds:F0} ms";
            labelMemory.Text = $"Memoria: {stats.MemoryBytes / 1024.0:F1} KB";

            if (stats.OriginalSizeBytes == 0)
            {
                labelRatio.Text = "Tasa de compresión: -";
            }
            else
            {
                labelRatio.Text =
                    $"Tasa de compresión: {stats.CompressedSizeBytes} / {stats.OriginalSizeBytes} = {stats.CompressionRatio:P2}";
            }
        }

        private void LogMessage(string message)
        {
            var time = DateTime.Now.ToString("HH:mm:ss");
            textLog.AppendText($"[{time}] {message}{Environment.NewLine}");
        }
    }
}
