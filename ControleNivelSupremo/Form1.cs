namespace ControleNivelSupremo
{
    public partial class Form1 : Form
    {

        


        public Form1()
        {
            InitializeComponent();
 




            TnDataHora.Enabled = true;
        }


        private void TnDataHora_Tick(object sender, EventArgs e)
        {
            // Implementação do método Horas
            DateTime agora = DateTime.Now;
            string data = agora.ToString("dd/MM/yyyy");
            string hora = agora.ToString("HH:mm:ss");
            LblDataSistema.Text = data;
            LblHoraSistema.Text = hora;
        }
    }


}
