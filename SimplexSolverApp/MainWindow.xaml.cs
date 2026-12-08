using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.IO;
using Microsoft.Win32;

namespace SimplexSolverApp
{
    /// <summary>
    /// Логика взаимодействия для MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private TextBox[,] matrixTextBoxes;
        private ComboBox[] signComboBoxes;
        private int numVars;
        private int numConstraints;
        public MainWindow()
        {
            InitializeComponent();
        }
        private void BtnGenerate_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                numVars = int.Parse(TxtNumVars.Text);
                numConstraints = int.Parse(TxtNumConstraints.Text);

                InputGrid.Children.Clear();
                InputGrid.RowDefinitions.Clear();
                InputGrid.ColumnDefinitions.Clear();

                for (int i = 0; i <= numConstraints + 1; i++)
                    InputGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

                for (int j = 0; j <= numVars + 2; j++)
                    InputGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                matrixTextBoxes = new TextBox[numConstraints + 1, numVars + 1];
                signComboBoxes = new ComboBox[numConstraints];

                for (int j = 0; j < numVars; j++) AddTextBlock("x" + (j + 1), 0, j + 1);
                AddTextBlock("Знак", 0, numVars + 1);
                AddTextBlock("Ресурс", 0, numVars + 2);

                for (int i = 0; i < numConstraints; i++)
                {
                    for (int j = 0; j < numVars; j++)
                    {
                        TextBox tb = CreateTextBox();
                        Grid.SetRow(tb, i + 1);
                        Grid.SetColumn(tb, j + 1);
                        InputGrid.Children.Add(tb);
                        matrixTextBoxes[i, j] = tb;
                    }

                    ComboBox cb = new ComboBox { Width = 50, Margin = new Thickness(2) };
                    cb.Items.Add("<="); cb.Items.Add(">="); cb.Items.Add("=");
                    cb.SelectedIndex = 0;
                    Grid.SetRow(cb, i + 1);
                    Grid.SetColumn(cb, numVars + 1);
                    InputGrid.Children.Add(cb);
                    signComboBoxes[i] = cb;

                    TextBox tbRhs = CreateTextBox();
                    Grid.SetRow(tbRhs, i + 1);
                    Grid.SetColumn(tbRhs, numVars + 2);
                    InputGrid.Children.Add(tbRhs);
                    matrixTextBoxes[i, numVars] = tbRhs;
                }

                AddTextBlock("Прибыль (C)", numConstraints + 1, 0);
                for (int j = 0; j < numVars; j++)
                {
                    TextBox tb = CreateTextBox();
                    Grid.SetRow(tb, numConstraints + 1);
                    Grid.SetColumn(tb, j + 1);
                    InputGrid.Children.Add(tb);
                    matrixTextBoxes[numConstraints, j] = tb;
                }

                if (numVars == 3 && numConstraints == 5)
                {
                    int[,] variant9 = {
                        { 1, 5, 1, 60 }, { 3, 0, 4, 80 }, { 6, 1, 0, 80 }, { 2, 3, 2, 50 }, { 0, 3, 4, 56 }
                    };
                    int[] profit = { 6, 5, 7 };

                    for (int i = 0; i < 5; i++)
                    {
                        for (int j = 0; j < 3; j++)
                            matrixTextBoxes[i, j].Text = variant9[i, j].ToString();
                        matrixTextBoxes[i, 3].Text = variant9[i, 3].ToString();
                    }

                    for (int j = 0; j < 3; j++)
                        matrixTextBoxes[5, j].Text = profit[j].ToString();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }

        private TextBox CreateTextBox()
        {
            return new TextBox { Width = 50, Margin = new Thickness(2), Text = "0", TextAlignment = TextAlignment.Center };
        }

        private void AddTextBlock(string text, int row, int col)
        {
            TextBlock tb = new TextBlock { Text = text, Margin = new Thickness(5), FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetRow(tb, row); Grid.SetColumn(tb, col);
            InputGrid.Children.Add(tb);
        }

        private void BtnSolve_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (matrixTextBoxes == null) return;

                double[,] A = new double[numConstraints, numVars];
                double[] b = new double[numConstraints];
                double[] c = new double[numVars];
                string[] signs = new string[numConstraints];

                for (int i = 0; i < numConstraints; i++)
                {
                    for (int j = 0; j < numVars; j++)
                        A[i, j] = double.Parse(matrixTextBoxes[i, j].Text);
                    b[i] = double.Parse(matrixTextBoxes[i, numVars].Text);
                    signs[i] = signComboBoxes[i].SelectedItem.ToString();
                }

                for (int j = 0; j < numVars; j++)
                    c[j] = double.Parse(matrixTextBoxes[numConstraints, j].Text);

                bool isMax = CmbObjective.SelectedIndex == 0;

                string result = SolveUniversalSimplex(A, b, c, signs, isMax);
                TxtResult.Text = result;
            }
            catch (Exception ex)
            {
                TxtResult.Text = "Ошибка: " + ex.Message;
            }
        }

        private string SolveUniversalSimplex(double[,] A, double[] b, double[] c, string[] signs, bool isMax)
        {
            int m = numConstraints;
            int n = numVars;

            if (!isMax)
                for (int i = 0; i < n; i++) c[i] = -c[i];

            int slackCount = 0, artificialCount = 0;
            for (int i = 0; i < m; i++)
            {
                if (signs[i] == "<=") slackCount++;
                else if (signs[i] == ">=") { slackCount++; artificialCount++; }
                else if (signs[i] == "=") artificialCount++;
            }

            int totalVars = n + slackCount + artificialCount;
            double[,] table = new double[m + 1, totalVars + 1];
            int[] basis = new int[m];

            int slackIdx = n;
            int artIdx = n + slackCount;
            double M = 1000000;

            for (int i = 0; i < m; i++)
            {
                for (int j = 0; j < n; j++) table[i, j] = A[i, j];

                if (signs[i] == "<=")
                {
                    table[i, slackIdx] = 1;
                    basis[i] = slackIdx;
                    slackIdx++;
                }
                else if (signs[i] == ">=")
                {
                    table[i, slackIdx] = -1;
                    slackIdx++;
                    table[i, artIdx] = 1;
                    basis[i] = artIdx;
                    artIdx++;
                }
                else if (signs[i] == "=")
                {
                    table[i, artIdx] = 1;
                    basis[i] = artIdx;
                    artIdx++;
                }

                table[i, totalVars] = b[i];
            }

            for (int j = 0; j < n; j++) table[m, j] = -c[j];
            for (int j = n + slackCount; j < totalVars; j++)
                table[m, j] = M;

            for (int i = 0; i < m; i++)
            {
                if (basis[i] >= n + slackCount)
                {
                    for (int j = 0; j <= totalVars; j++)
                        table[m, j] -= table[i, j] * M;
                }
            }

            int iterations = 0;
            while (iterations++ < 1000)
            {
                int pivotCol = -1;
                double minVal = -1e-6;
                for (int j = 0; j < totalVars; j++)
                {
                    if (table[m, j] < minVal)
                    {
                        minVal = table[m, j];
                        pivotCol = j;
                    }
                }

                if (pivotCol == -1) break;

                int pivotRow = -1;
                double minRatio = double.MaxValue;
                for (int i = 0; i < m; i++)
                {
                    if (table[i, pivotCol] > 1e-6)
                    {
                        double ratio = table[i, totalVars] / table[i, pivotCol];
                        if (ratio < minRatio)
                        {
                            minRatio = ratio;
                            pivotRow = i;
                        }
                    }
                }

                if (pivotRow == -1) return "Нет решения";

                double pivotElement = table[pivotRow, pivotCol];
                for (int j = 0; j <= totalVars; j++) table[pivotRow, j] /= pivotElement;

                for (int i = 0; i <= m; i++)
                {
                    if (i != pivotRow)
                    {
                        double factor = table[i, pivotCol];
                        for (int j = 0; j <= totalVars; j++)
                            table[i, j] -= factor * table[pivotRow, j];
                    }
                }
                basis[pivotRow] = pivotCol;
            }

            double[] x = new double[n];
            for (int i = 0; i < m; i++)
            {
                if (basis[i] < n)
                    x[basis[i]] = table[i, totalVars];
            }

            for (int i = 0; i < m; i++)
            {
                if (basis[i] >= n + slackCount && table[i, totalVars] > 1e-6)
                    return "Нет решения";
            }

            double result = table[m, totalVars];
            if (!isMax) result = -result;

            string res = "";
            for (int j = 0; j < n; j++) res += $"x{j + 1} = {Math.Round(x[j], 2)}\n";
            res += $"F = {Math.Round(result, 2)}";

            return res;
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            if (matrixTextBoxes == null) return;
            foreach (var tb in matrixTextBoxes) tb.Text = "0";
            TxtResult.Text = "";
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (matrixTextBoxes == null) return;
            SaveFileDialog sfd = new SaveFileDialog { Filter = "Text files (*.txt)|*.txt" };
            if (sfd.ShowDialog() == true)
            {
                using (StreamWriter sw = new StreamWriter(sfd.FileName))
                {
                    sw.WriteLine($"{numVars};{numConstraints};{CmbObjective.SelectedIndex}");
                    for (int i = 0; i <= numConstraints; i++)
                    {
                        for (int j = 0; j <= numVars; j++) sw.Write(matrixTextBoxes[i, j].Text + (j < numVars ? ";" : ""));
                        if (i < numConstraints) sw.Write(";" + signComboBoxes[i].SelectedItem.ToString());
                        sw.WriteLine();
                    }
                }
            }
        }

        private void BtnLoad_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog { Filter = "Text files (*.txt)|*.txt" };
            if (ofd.ShowDialog() == true)
            {
                string[] lines = File.ReadAllLines(ofd.FileName);
                string[] dims = lines[0].Split(';');
                TxtNumVars.Text = dims[0]; TxtNumConstraints.Text = dims[1]; CmbObjective.SelectedIndex = int.Parse(dims[2]);

                BtnGenerate_Click(null, null);

                for (int i = 0; i <= numConstraints; i++)
                {
                    string[] values = lines[i + 1].Split(';');
                    for (int j = 0; j <= numVars; j++) matrixTextBoxes[i, j].Text = values[j];
                    if (i < numConstraints) signComboBoxes[i].SelectedItem = values[numVars + 1];
                }
            }
        }
    }
}

