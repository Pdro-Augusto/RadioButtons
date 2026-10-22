namespace RadioButtons
{
    public partial class MainPage : ContentPage
    {
        CurrencyConverter currencyConverter;

        public MainPage()
        {
            InitializeComponent();

            currencyConverter = new CurrencyConverter();
        }

        private void RadioButton_CheckedChanged(object sender, CheckedChangedEventArgs e)
        {
            // 3. Utilizar as cotações atualizadas.

            RadioButton rb = sender as RadioButton;

            if (rb.Content.Equals("Dolar"))
            {
                lbValorConvertido.Text =
                    String.Format("{0:F2}",
                    Convert.ToSingle(txValor.Text) / 4.98f);
            }

            if (rb.Content.Equals("Euro"))
            {
                lbValorConvertido.Text =
                    String.Format("{0:F2}",
                    Convert.ToSingle(txValor.Text) / 5.60f);
            }

            if (rb.Content.Equals("Pesos"))
            {
                lbValorConvertido.Text =
                    String.Format("{0:F2}",
                    Convert.ToSingle(txValor.Text) / 0.003276f);
            }


        }

        private void OnPicker_SelectedIndexChanged(object sender, EventArgs e)
        {
            var picker = (Picker)sender;
            int selectedIndex = picker.SelectedIndex;
        }

        private async void btConverterPicker_Clicked(object sender, EventArgs e)
        {
            string from = pickFrom.SelectedItem as string;
            string to = pickTo.SelectedItem as string;

            if (from == null || to == null)
            {
                lbValorConvertidoPicker.Text = "Escolha as moedas de origem e destino.";
                return;
            }

            if (!decimal.TryParse(txValor.Text, out decimal amount))
            {
                lbValorConvertidoPicker.Text = "Valor inválido.";
                return;
            }

            // Aguarda as cotações (online ou salvas no dispositivo)
            await currencyConverter.InitializationTask;

            if (!currencyConverter.IsReady)
            {
                lbValorConvertidoPicker.Text = "";
                lbStatus.Text = "Sem internet e sem cotações salvas no dispositivo.";
                return;
            }

            try
            {
                decimal convertedValue =
                    currencyConverter.ConvertValue(amount, from, to);

                lbValorConvertidoPicker.Text =
                    String.Format("{0:N2} {1}", convertedValue, to);

                lbStatus.Text = currencyConverter.UsingCachedData
                    ? "Modo offline: usando as últimas cotações salvas."
                    : "Cotações atualizadas (online).";
            }
            catch (Exception ex)
            {
                lbValorConvertidoPicker.Text = ex.Message;
            }
        }
    }
}
