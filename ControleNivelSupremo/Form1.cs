namespace ControleNivelSupremo
{
    public partial class Form1 : Form
    {
        // =============================================
        // ENUMERAÇÕES
        // =============================================
        private enum ModoOperacao
        {
            Nenhum,
            Manual,
            Automatico,
            Simulacao,
            Emergencia,
            Manutencao
        }

        // =============================================
        // VARIÁVEIS DE ESTADO DO SISTEMA
        // =============================================
        private ModoOperacao modoAtual = ModoOperacao.Nenhum;

        // Estado do tanque
        private double nivelTanque = 0;            // 0 a 100 (percentual)
        private const double capacidadeTotalLitros = 1000;

        // Estado das válvulas e bombas
        private bool valvulaEntradaAberta = false;
        private bool valvulaSaidaAberta = false;
        private bool bombaEntradaLigada = false;
        private bool bombaSaidaLigada = false;

        // Vazões simuladas (L/min)
        private double vazaoEntrada = 0;
        private double vazaoSaida = 0;
        private const double vazaoEntradaBase = 1000.0;  // 1000 L/min → enche 1000L em ~1 min
        private const double vazaoSaidaBase = 700.0;     // 700 L/min → esvazia em ~1.4 min

        // Simulação - controle de direção
        private bool simulacaoEnchendo = true;

        // Automático - controle de estado
        private bool autoEnchendo = true;

        // Emergência ativa
        private bool emergenciaAtiva = false;

        // Timers
        private System.Windows.Forms.Timer timerProcesso = null!;
        private System.Windows.Forms.Timer timerIndicadores = null!;

        // Controles criados dinamicamente (histórico e tempo)
        private ListBox lstAlarmes = null!;
        private ListBox lstEventos = null!;
        private Label lblTempoTotalLigado = null!;
        private Label lblTempoOperacao2 = null!;
        private Label lblTempoEmergencia = null!;
        private Label lblTempoManutencao = null!;
        private Label lblModoAtual = null!;

        // Contadores de tempo (em segundos)
        private int tempoTotalLigado = 0;
        private int tempoEmOperacao = 0;
        private int tempoEmEmergencia = 0;
        private int tempoEmManutencao = 0;
        private DateTime inicioSistema;

        // =============================================
        // CONSTRUTOR
        // =============================================
        public Form1()
        {
            InitializeComponent();

            inicioSistema = DateTime.Now;

            CriarControlesDinamicos();
            ConfigurarTimers();
            ConfigurarEventosBotoes();
            InicializarEstadoVisual();

            TnDataHora.Enabled = true;
        }

        // =============================================
        // CRIAÇÃO DE CONTROLES DINÂMICOS
        // =============================================
        private void CriarControlesDinamicos()
        {
            CriarListBoxAlarmes();
            CriarListBoxEventos();
            CriarLabelsTempoOperacao();
            CriarLabelModoAtual();
        }

        private void CriarListBoxAlarmes()
        {
            lstAlarmes = new ListBox();
            lstAlarmes.Location = new Point(5, 38);
            lstAlarmes.Size = new Size(368, 193);
            lstAlarmes.Font = new Font("Segoe UI", 8F);
            lstAlarmes.BackColor = Color.White;
            lstAlarmes.BorderStyle = BorderStyle.None;
            PnHistoricoAlarmes.Controls.Add(lstAlarmes);
        }

        private void CriarListBoxEventos()
        {
            lstEventos = new ListBox();
            lstEventos.Location = new Point(5, 38);
            lstEventos.Size = new Size(372, 193);
            lstEventos.Font = new Font("Segoe UI", 8F);
            lstEventos.BackColor = Color.White;
            lstEventos.BorderStyle = BorderStyle.None;
            PnHistoricoEventos.Controls.Add(lstEventos);
        }

        private void CriarLabelsTempoOperacao()
        {
            int yInicio = 45;
            int espacamento = 45;

            // Tempo total ligado
            CriarLabelTempo("Tempo Total Ligado:", yInicio, out Label lblTitTotalLigado, out lblTempoTotalLigado);
            PnTempoOperacao.Controls.Add(lblTitTotalLigado);
            PnTempoOperacao.Controls.Add(lblTempoTotalLigado);

            // Tempo em operação
            CriarLabelTempo("Tempo em Operação:", yInicio + espacamento, out Label lblTitOperacao, out lblTempoOperacao2);
            PnTempoOperacao.Controls.Add(lblTitOperacao);
            PnTempoOperacao.Controls.Add(lblTempoOperacao2);

            // Tempo em emergência
            CriarLabelTempo("Tempo em Emergência:", yInicio + espacamento * 2, out Label lblTitEmergencia, out lblTempoEmergencia);
            PnTempoOperacao.Controls.Add(lblTitEmergencia);
            PnTempoOperacao.Controls.Add(lblTempoEmergencia);

            // Tempo em manutenção
            CriarLabelTempo("Tempo em Manutenção:", yInicio + espacamento * 3, out Label lblTitManutencao, out lblTempoManutencao);
            PnTempoOperacao.Controls.Add(lblTitManutencao);
            PnTempoOperacao.Controls.Add(lblTempoManutencao);
        }

        private void CriarLabelTempo(string titulo, int y, out Label lblTitulo, out Label lblValor)
        {
            lblTitulo = new Label();
            lblTitulo.Text = titulo;
            lblTitulo.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lblTitulo.Location = new Point(10, y);
            lblTitulo.AutoSize = true;

            lblValor = new Label();
            lblValor.Text = "00:00:00";
            lblValor.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            lblValor.ForeColor = Color.DarkBlue;
            lblValor.Location = new Point(10, y + 18);
            lblValor.AutoSize = true;
        }

        private void CriarLabelModoAtual()
        {
            lblModoAtual = new Label();
            lblModoAtual.Text = "MODO: NENHUM";
            lblModoAtual.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            lblModoAtual.ForeColor = Color.DarkBlue;
            lblModoAtual.Location = new Point(15, 8);
            lblModoAtual.AutoSize = true;
            PnHeader.Controls.Add(lblModoAtual);
        }

        // =============================================
        // CONFIGURAÇÃO DOS TIMERS
        // =============================================
        private void ConfigurarTimers()
        {
            // Timer do processo (simula o enchimento/esvaziamento) - 500ms
            timerProcesso = new System.Windows.Forms.Timer();
            timerProcesso.Interval = 500;
            timerProcesso.Tick += TimerProcesso_Tick;

            // Timer dos indicadores (atualiza UI e contadores) - 1000ms
            timerIndicadores = new System.Windows.Forms.Timer();
            timerIndicadores.Interval = 1000;
            timerIndicadores.Tick += TimerIndicadores_Tick;
            timerIndicadores.Enabled = true;
        }

        // =============================================
        // CONFIGURAÇÃO DOS EVENTOS DOS BOTÕES
        // =============================================
        private void ConfigurarEventosBotoes()
        {
            // Botões de modo de operação
            BtnModoManual.Click += BtnModoManual_Click;
            BtnModoAutomatico.Click += BtnModoAutomatico_Click;
            BtnModoSimulacao.Click += BtnModoSimulacao_Click;
            BtnModoEmergencia.Click += BtnModoEmergencia_Click;
            BtnModoManutencao.Click += BtnModoManutencao_Click;

            // Botões de controle manual - Válvula Entrada
            BtnAbrirValvulaEntrada.Click += BtnAbrirValvulaEntrada_Click;
            BtnFecharValvulaEntrada.Click += BtnFecharValvulaEntrada_Click;

            // Botões de controle manual - Válvula Saída
            BtnAbrirValvulaSaida.Click += BtnAbrirValvulaSaida_Click;
            BtnFecharValvulaSaida.Click += BtnFecharValvulaSaida_Click;

            // Botões de controle manual - Bomba Entrada
            BtnAbrirBombaEntrada.Click += BtnAbrirBombaEntrada_Click;
            BtnFecharBombaEntrada.Click += BtnFecharBombaEntrada_Click;

            // Botões de controle manual - Bomba Saída
            BtnAbrirBombaSaida.Click += BtnAbrirBombaSaida_Click;
            BtnFecharBombaSaida.Click += BtnFecharBombaSaida_Click;

            // Botão de emergência (imagem)
            ImgBotaoEMnormal.Click += ImgBotaoEmergencia_Click;
            ImgBotaoEMapertado.Click += ImgBotaoEmergencia_Click;
        }

        // =============================================
        // ESTADO VISUAL INICIAL
        // =============================================
        private void InicializarEstadoVisual()
        {
            AtualizarImagemTanque();
            AtualizarStatusBombas();
            AtualizarIndicadores();
            DesabilitarControleManual();
            RegistrarEvento("Sistema iniciado");
        }

        // =============================================
        // TICK DO RELÓGIO (DATA/HORA)
        // =============================================
        private void TnDataHora_Tick(object sender, EventArgs e)
        {
            DateTime agora = DateTime.Now;
            LblDataSistema.Text = agora.ToString("dd/MM/yyyy");
            LblHoraSistema.Text = agora.ToString("HH:mm:ss");
        }

        // =============================================
        // TICK DO PROCESSO (ENCHIMENTO/ESVAZIAMENTO)
        // =============================================
        private void TimerProcesso_Tick(object? sender, EventArgs e)
        {
            ExecutarProcesso();
            AtualizarImagemTanque();
            AtualizarIndicadores();
            VerificarAlarmes();
        }

        private void ExecutarProcesso()
        {
            double deltaEnchimento = 0;
            double deltaEsvaziamento = 0;

            // Intervalo do timer em minutos
            double intervaloMinutos = timerProcesso.Interval / 1000.0 / 60.0;

            // Calcula enchimento: quantos % o tanque sobe por tick
            // Fórmula: (vazão L/min * intervalo min) / capacidade L * 100%
            if (valvulaEntradaAberta && bombaEntradaLigada)
            {
                deltaEnchimento = (vazaoEntradaBase * intervaloMinutos / capacidadeTotalLitros) * 100.0;
                vazaoEntrada = vazaoEntradaBase;
            }
            else
            {
                vazaoEntrada = 0;
            }

            // Calcula esvaziamento
            if (valvulaSaidaAberta && bombaSaidaLigada)
            {
                deltaEsvaziamento = (vazaoSaidaBase * intervaloMinutos / capacidadeTotalLitros) * 100.0;
                vazaoSaida = vazaoSaidaBase;
            }
            else
            {
                vazaoSaida = 0;
            }

            // Aplica mudança no nível
            nivelTanque += deltaEnchimento - deltaEsvaziamento;
            nivelTanque = Math.Clamp(nivelTanque, 0, 100);

            // Controle automático
            if (modoAtual == ModoOperacao.Automatico)
            {
                ExecutarControleAutomatico();
            }

            // Controle simulação
            if (modoAtual == ModoOperacao.Simulacao)
            {
                ExecutarControleSimulacao();
            }
        }

        // =============================================
        // TICK DOS INDICADORES (1 SEGUNDO)
        // =============================================
        private void TimerIndicadores_Tick(object? sender, EventArgs e)
        {
            AtualizarContadoresTempo();
            AtualizarLabelsTempoOperacao();
            AtualizarIndicadores();
        }

        // =============================================
        // MODOS DE OPERAÇÃO
        // =============================================

        // --- MODO MANUAL ---
        private void BtnModoManual_Click(object? sender, EventArgs e)
        {
            AtivarModoManual();
        }

        private void AtivarModoManual()
        {
            if (emergenciaAtiva) return;

            modoAtual = ModoOperacao.Manual;
            emergenciaAtiva = false;

            HabilitarControleManual();
            PararProcessoAutomatico();
            timerProcesso.Enabled = true;

            AtualizarLabelModo();
            DestacaBotaoModo(BtnModoManual);
            RegistrarEvento("Modo Manual ativado");
        }

        // --- MODO AUTOMÁTICO ---
        private void BtnModoAutomatico_Click(object? sender, EventArgs e)
        {
            AtivarModoAutomatico();
        }

        private void AtivarModoAutomatico()
        {
            if (emergenciaAtiva) return;

            modoAtual = ModoOperacao.Automatico;
            autoEnchendo = true;

            DesabilitarControleManual();
            IniciarEnchimento();
            timerProcesso.Enabled = true;

            AtualizarLabelModo();
            DestacaBotaoModo(BtnModoAutomatico);
            RegistrarEvento("Modo Automático ativado");
        }

        private void ExecutarControleAutomatico()
        {
            // Impedir transbordamento (prioridade máxima)
            if (nivelTanque >= 100)
            {
                PararEnchimento();
                autoEnchendo = false;
                RegistrarAlarme("TRANSBORDAMENTO impedido pelo modo automático!");
                return;
            }

            // Enchendo → ao atingir 80%, para o enchimento e inicia esvaziamento
            if (autoEnchendo && nivelTanque >= 80)
            {
                autoEnchendo = false;
                PararEnchimento();
                IniciarEsvaziamento();
                RegistrarEvento("[AUTO] Enchimento parado em " + nivelTanque.ToString("F0") + "% - iniciando esvaziamento");
            }
            // Esvaziando → ao cair abaixo de 20%, para esvaziamento e reinicia enchimento
            else if (!autoEnchendo && nivelTanque <= 20)
            {
                autoEnchendo = true;
                PararEsvaziamento();
                IniciarEnchimento();
                RegistrarEvento("[AUTO] Enchimento reiniciado - nível em " + nivelTanque.ToString("F0") + "%");
            }
        }

        // --- MODO SIMULAÇÃO ---
        private void BtnModoSimulacao_Click(object? sender, EventArgs e)
        {
            AtivarModoSimulacao();
        }

        private void AtivarModoSimulacao()
        {
            if (emergenciaAtiva) return;

            modoAtual = ModoOperacao.Simulacao;
            simulacaoEnchendo = true;

            DesabilitarControleManual();
            IniciarEnchimento();
            timerProcesso.Enabled = true;

            AtualizarLabelModo();
            DestacaBotaoModo(BtnModoSimulacao);
            RegistrarEvento("Modo Simulação ativado");
        }

        private void ExecutarControleSimulacao()
        {
            if (simulacaoEnchendo)
            {
                if (nivelTanque >= 95)
                {
                    simulacaoEnchendo = false;
                    PararEnchimento();
                    IniciarEsvaziamento();
                    RegistrarEvento("[SIM] Alternando para esvaziamento");
                }
            }
            else
            {
                if (nivelTanque <= 5)
                {
                    simulacaoEnchendo = true;
                    PararEsvaziamento();
                    IniciarEnchimento();
                    RegistrarEvento("[SIM] Alternando para enchimento");
                }
            }
        }

        // --- MODO EMERGÊNCIA ---
        private void BtnModoEmergencia_Click(object? sender, EventArgs e)
        {
            AtivarModoEmergencia();
        }

        private void ImgBotaoEmergencia_Click(object? sender, EventArgs e)
        {
            if (emergenciaAtiva)
            {
                DesativarModoEmergencia();
            }
            else
            {
                AtivarModoEmergencia();
            }
        }

        private void AtivarModoEmergencia()
        {
            modoAtual = ModoOperacao.Emergencia;
            emergenciaAtiva = true;

            // Fechar tudo
            FecharTodasValvulas();
            DesligarTodasBombas();
            timerProcesso.Enabled = false;

            // Bloquear comandos manuais
            DesabilitarControleManual();
            DesabilitarBotoesModo();

            // Alerta visual
            ImgBotaoEMnormal.Visible = false;
            ImgBotaoEMapertado.Visible = true;
            PnEmergencia.BackColor = Color.Red;
            LblParadaEmergencia.ForeColor = Color.White;

            AtualizarLabelModo();
            AtualizarStatusBombas();
            AtualizarIndicadores();

            RegistrarEvento("⚠ MODO EMERGÊNCIA ATIVADO ⚠");
            RegistrarAlarme("EMERGÊNCIA: Sistema interrompido!");
        }

        private void DesativarModoEmergencia()
        {
            emergenciaAtiva = false;
            modoAtual = ModoOperacao.Nenhum;

            // Restaurar visual
            ImgBotaoEMnormal.Visible = true;
            ImgBotaoEMapertado.Visible = false;
            PnEmergencia.BackColor = Color.MistyRose;
            LblParadaEmergencia.ForeColor = Color.Black;

            HabilitarBotoesModo();
            AtualizarLabelModo();

            RegistrarEvento("Emergência desativada - Sistema pronto");
        }

        // --- MODO MANUTENÇÃO ---
        private void BtnModoManutencao_Click(object? sender, EventArgs e)
        {
            AtivarModoManutencao();
        }

        private void AtivarModoManutencao()
        {
            if (emergenciaAtiva) return;

            modoAtual = ModoOperacao.Manutencao;

            PararProcessoAutomatico();
            HabilitarControleManual();
            timerProcesso.Enabled = true;

            AtualizarLabelModo();
            DestacaBotaoModo(BtnModoManutencao);
            RegistrarEvento("Modo Manutenção ativado - Sistema em manutenção");

            MessageBox.Show("Sistema em manutenção.\nAlarmes automáticos desativados.\nPermitido operar válvulas e bombas individualmente.",
                "MANUTENÇÃO", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // =============================================
        // CONTROLE DE VÁLVULAS E BOMBAS
        // =============================================

        // -- Válvula Entrada --
        private void BtnAbrirValvulaEntrada_Click(object? sender, EventArgs e)
        {
            AbrirValvulaEntrada();
        }

        private void BtnFecharValvulaEntrada_Click(object? sender, EventArgs e)
        {
            FecharValvulaEntrada();
        }

        private void AbrirValvulaEntrada()
        {
            valvulaEntradaAberta = true;
            RegistrarEvento("Válvula de entrada ABERTA");
        }

        private void FecharValvulaEntrada()
        {
            valvulaEntradaAberta = false;
            RegistrarEvento("Válvula de entrada FECHADA");
        }

        // -- Válvula Saída --
        private void BtnAbrirValvulaSaida_Click(object? sender, EventArgs e)
        {
            AbrirValvulaSaida();
        }

        private void BtnFecharValvulaSaida_Click(object? sender, EventArgs e)
        {
            FecharValvulaSaida();
        }

        private void AbrirValvulaSaida()
        {
            valvulaSaidaAberta = true;
            RegistrarEvento("Válvula de saída ABERTA");
        }

        private void FecharValvulaSaida()
        {
            valvulaSaidaAberta = false;
            RegistrarEvento("Válvula de saída FECHADA");
        }

        // -- Bomba Entrada --
        private void BtnAbrirBombaEntrada_Click(object? sender, EventArgs e)
        {
            LigarBombaEntrada();
        }

        private void BtnFecharBombaEntrada_Click(object? sender, EventArgs e)
        {
            DesligarBombaEntrada();
        }

        private void LigarBombaEntrada()
        {
            bombaEntradaLigada = true;
            AtualizarStatusBombas();
            RegistrarEvento("Bomba de entrada LIGADA");
        }

        private void DesligarBombaEntrada()
        {
            bombaEntradaLigada = false;
            AtualizarStatusBombas();
            RegistrarEvento("Bomba de entrada DESLIGADA");
        }

        // -- Bomba Saída --
        private void BtnAbrirBombaSaida_Click(object? sender, EventArgs e)
        {
            LigarBombaSaida();
        }

        private void BtnFecharBombaSaida_Click(object? sender, EventArgs e)
        {
            DesligarBombaSaida();
        }

        private void LigarBombaSaida()
        {
            bombaSaidaLigada = true;
            AtualizarStatusBombas();
            RegistrarEvento("Bomba de saída LIGADA");
        }

        private void DesligarBombaSaida()
        {
            bombaSaidaLigada = false;
            AtualizarStatusBombas();
            RegistrarEvento("Bomba de saída DESLIGADA");
        }

        // =============================================
        // FUNÇÕES AUXILIARES DE ENCHIMENTO/ESVAZIAMENTO
        // =============================================
        private void IniciarEnchimento()
        {
            valvulaEntradaAberta = true;
            bombaEntradaLigada = true;
            valvulaSaidaAberta = false;
            bombaSaidaLigada = false;
            AtualizarStatusBombas();
            RegistrarEvento("Enchimento iniciado");
        }

        private void PararEnchimento()
        {
            valvulaEntradaAberta = false;
            bombaEntradaLigada = false;
            AtualizarStatusBombas();
        }

        private void IniciarEsvaziamento()
        {
            valvulaSaidaAberta = true;
            bombaSaidaLigada = true;
            valvulaEntradaAberta = false;
            bombaEntradaLigada = false;
            AtualizarStatusBombas();
            RegistrarEvento("Esvaziamento iniciado");
        }

        private void PararEsvaziamento()
        {
            valvulaSaidaAberta = false;
            bombaSaidaLigada = false;
            AtualizarStatusBombas();
        }

        private void PararProcessoAutomatico()
        {
            timerProcesso.Enabled = false;
        }

        private void FecharTodasValvulas()
        {
            valvulaEntradaAberta = false;
            valvulaSaidaAberta = false;
            vazaoEntrada = 0;
            vazaoSaida = 0;
        }

        private void DesligarTodasBombas()
        {
            bombaEntradaLigada = false;
            bombaSaidaLigada = false;
        }

        // =============================================
        // HABILITAÇÃO/DESABILITAÇÃO DE CONTROLES
        // =============================================
        private void HabilitarControleManual()
        {
            BtnAbrirValvulaEntrada.Enabled = true;
            BtnFecharValvulaEntrada.Enabled = true;
            BtnAbrirValvulaSaida.Enabled = true;
            BtnFecharValvulaSaida.Enabled = true;
            BtnAbrirBombaEntrada.Enabled = true;
            BtnFecharBombaEntrada.Enabled = true;
            BtnAbrirBombaSaida.Enabled = true;
            BtnFecharBombaSaida.Enabled = true;
        }

        private void DesabilitarControleManual()
        {
            BtnAbrirValvulaEntrada.Enabled = false;
            BtnFecharValvulaEntrada.Enabled = false;
            BtnAbrirValvulaSaida.Enabled = false;
            BtnFecharValvulaSaida.Enabled = false;
            BtnAbrirBombaEntrada.Enabled = false;
            BtnFecharBombaEntrada.Enabled = false;
            BtnAbrirBombaSaida.Enabled = false;
            BtnFecharBombaSaida.Enabled = false;
        }

        private void HabilitarBotoesModo()
        {
            BtnModoManual.Enabled = true;
            BtnModoAutomatico.Enabled = true;
            BtnModoSimulacao.Enabled = true;
            BtnModoEmergencia.Enabled = true;
            BtnModoManutencao.Enabled = true;
        }

        private void DesabilitarBotoesModo()
        {
            BtnModoManual.Enabled = false;
            BtnModoAutomatico.Enabled = false;
            BtnModoSimulacao.Enabled = false;
            BtnModoEmergencia.Enabled = false;
            BtnModoManutencao.Enabled = false;
        }

        private void DestacaBotaoModo(Button botaoAtivo)
        {
            // Restaura todos
            BtnModoManual.BackColor = SystemColors.Control;
            BtnModoManual.ForeColor = Color.Black;
            BtnModoAutomatico.BackColor = SystemColors.Control;
            BtnModoAutomatico.ForeColor = Color.Black;
            BtnModoSimulacao.BackColor = SystemColors.Control;
            BtnModoSimulacao.ForeColor = Color.Black;
            BtnModoEmergencia.BackColor = SystemColors.Control;
            BtnModoEmergencia.ForeColor = Color.Black;
            BtnModoManutencao.BackColor = SystemColors.Control;
            BtnModoManutencao.ForeColor = Color.Black;

            // Destaca o ativo
            botaoAtivo.BackColor = Color.DarkBlue;
            botaoAtivo.ForeColor = Color.White;
        }

        // =============================================
        // ATUALIZAÇÃO DA IMAGEM DO TANQUE
        // =============================================
        private void AtualizarImagemTanque()
        {
            // Esconde todas as imagens
            Img01TanqueVazio.Visible = false;
            Img02Enchimento25.Visible = false;
            Img03Enchimento50.Visible = false;
            Img04Enchimento75.Visible = false;
            Img05TanqueCheio100.Visible = false;
            Img06Esvaziamento75.Visible = false;
            Img07Esvaziamento50.Visible = false;
            Img08Esvaziamento25.Visible = false;

            bool esvaziando = valvulaSaidaAberta && bombaSaidaLigada && !bombaEntradaLigada;

            if (nivelTanque < 25)
            {
                Img01TanqueVazio.Visible = true;
            }
            else if (nivelTanque < 50)
            {
                if (esvaziando)
                    Img08Esvaziamento25.Visible = true;
                else
                    Img02Enchimento25.Visible = true;
            }
            else if (nivelTanque < 75)
            {
                if (esvaziando)
                    Img07Esvaziamento50.Visible = true;
                else
                    Img03Enchimento50.Visible = true;
            }
            else if (nivelTanque < 100)
            {
                if (esvaziando)
                    Img06Esvaziamento75.Visible = true;
                else
                    Img04Enchimento75.Visible = true;
            }
            else
            {
                Img05TanqueCheio100.Visible = true;
            }
        }

        // =============================================
        // ATUALIZAÇÃO DO STATUS DAS BOMBAS
        // =============================================
        private void AtualizarStatusBombas()
        {
            // Bomba Entrada
            PnBombaVerdeEntrada.Visible = bombaEntradaLigada;
            PnBombaVermelhaEntrada.Visible = !bombaEntradaLigada;
            ImgBombaCinzaEntrada.Visible = false;

            // Bomba Saída
            PnBombaVerdeSaida.Visible = bombaSaidaLigada;
            PnBombaVermelhaSaida.Visible = !bombaSaidaLigada;
            ImgBombaCinzaSaida.Visible = false;

            // Modo manutenção: mostrar cinza (manutenção)
            if (modoAtual == ModoOperacao.Manutencao)
            {
                if (!bombaEntradaLigada)
                {
                    PnBombaVermelhaEntrada.Visible = false;
                    ImgBombaCinzaEntrada.Visible = true;
                }
                if (!bombaSaidaLigada)
                {
                    PnBombaVermelhaSaida.Visible = false;
                    ImgBombaCinzaSaida.Visible = true;
                }
            }
        }

        // =============================================
        // ATUALIZAÇÃO DOS INDICADORES
        // =============================================
        private void AtualizarIndicadores()
        {
            AtualizarVazoes();
            AtualizarPercentualTanque();
            AtualizarVolumeTanque();
            AtualizarTempoRestanteEnchimento();
            AtualizarTempoRestanteEsvaziamento();
        }

        private void AtualizarVazoes()
        {
            LblVazaoEntrada.Text = vazaoEntrada.ToString("F0");
            LblVazaoSaida.Text = vazaoSaida.ToString("F0");
        }

        private void AtualizarPercentualTanque()
        {
            LblPercentualTanque.Text = nivelTanque.ToString("F0");
        }

        private void AtualizarVolumeTanque()
        {
            double volumeAtual = (nivelTanque / 100.0) * capacidadeTotalLitros;
            LblVolumeLitros.Text = volumeAtual.ToString("F0");
        }

        private void AtualizarTempoRestanteEnchimento()
        {
            if (vazaoEntrada > 0 && nivelTanque < 100)
            {
                double litrosRestantes = ((100 - nivelTanque) / 100.0) * capacidadeTotalLitros;
                double minutosRestantes = litrosRestantes / vazaoEntrada;
                TimeSpan ts = TimeSpan.FromMinutes(minutosRestantes);
                LblTempoRestanteEnchimento.Text = ts.ToString(@"mm\:ss");
            }
            else
            {
                LblTempoRestanteEnchimento.Text = "--:--";
            }
        }

        private void AtualizarTempoRestanteEsvaziamento()
        {
            if (vazaoSaida > 0 && nivelTanque > 0)
            {
                double litrosRestantes = (nivelTanque / 100.0) * capacidadeTotalLitros;
                double minutosRestantes = litrosRestantes / vazaoSaida;
                TimeSpan ts = TimeSpan.FromMinutes(minutosRestantes);
                LblTempoRestanteEsvaziamento.Text = ts.ToString(@"mm\:ss");
            }
            else
            {
                LblTempoRestanteEsvaziamento.Text = "--:--";
            }
        }

        // =============================================
        // ATUALIZAÇÃO DO LABEL DO MODO ATUAL
        // =============================================
        private void AtualizarLabelModo()
        {
            string texto = modoAtual switch
            {
                ModoOperacao.Manual => "MODO: MANUAL",
                ModoOperacao.Automatico => "MODO: AUTOMÁTICO",
                ModoOperacao.Simulacao => "MODO: SIMULAÇÃO",
                ModoOperacao.Emergencia => "MODO: EMERGÊNCIA",
                ModoOperacao.Manutencao => "MODO: MANUTENÇÃO",
                _ => "MODO: NENHUM"
            };

            lblModoAtual.Text = texto;

            lblModoAtual.ForeColor = modoAtual switch
            {
                ModoOperacao.Emergencia => Color.Red,
                ModoOperacao.Manutencao => Color.DarkOrange,
                _ => Color.DarkBlue
            };
        }

        // =============================================
        // CONTADORES DE TEMPO
        // =============================================
        private void AtualizarContadoresTempo()
        {
            tempoTotalLigado++;

            if (modoAtual == ModoOperacao.Emergencia)
            {
                tempoEmEmergencia++;
            }
            else if (modoAtual == ModoOperacao.Manutencao)
            {
                tempoEmManutencao++;
            }
            else if (modoAtual != ModoOperacao.Nenhum)
            {
                tempoEmOperacao++;
            }
        }

        private void AtualizarLabelsTempoOperacao()
        {
            lblTempoTotalLigado.Text = FormatarTempo(tempoTotalLigado);
            lblTempoOperacao2.Text = FormatarTempo(tempoEmOperacao);
            lblTempoEmergencia.Text = FormatarTempo(tempoEmEmergencia);
            lblTempoManutencao.Text = FormatarTempo(tempoEmManutencao);
        }

        private string FormatarTempo(int totalSegundos)
        {
            TimeSpan ts = TimeSpan.FromSeconds(totalSegundos);
            return ts.ToString(@"hh\:mm\:ss");
        }

        // =============================================
        // VERIFICAÇÃO DE ALARMES
        // =============================================
        private void VerificarAlarmes()
        {
            // Não verifica alarmes em modo manutenção
            if (modoAtual == ModoOperacao.Manutencao) return;

            if (nivelTanque >= 100)
            {
                RegistrarAlarme("TRANSBORDAMENTO: Nível atingiu 100%!");
                PararEnchimento();
            }
            else if (nivelTanque >= 90)
            {
                RegistrarAlarme("NÍVEL CRÍTICO ALTO: " + nivelTanque.ToString("F0") + "%");
            }
            else if (nivelTanque <= 5 && nivelTanque > 0)
            {
                RegistrarAlarme("NÍVEL CRÍTICO BAIXO: " + nivelTanque.ToString("F0") + "%");
            }
        }

        // =============================================
        // REGISTRO DE ALARMES E EVENTOS
        // =============================================
        private void RegistrarAlarme(string mensagem)
        {
            string registro = DateTime.Now.ToString("HH:mm:ss") + " - " + mensagem;

            // Evita alarmes duplicados consecutivos
            if (lstAlarmes.Items.Count > 0 && lstAlarmes.Items[0].ToString() == registro)
                return;

            lstAlarmes.Items.Insert(0, registro);

            // Limita a 100 registros
            if (lstAlarmes.Items.Count > 100)
                lstAlarmes.Items.RemoveAt(lstAlarmes.Items.Count - 1);
        }

        private void RegistrarEvento(string mensagem)
        {
            string registro = DateTime.Now.ToString("HH:mm:ss") + " - " + mensagem;
            lstEventos.Items.Insert(0, registro);

            // Limita a 100 registros
            if (lstEventos.Items.Count > 100)
                lstEventos.Items.RemoveAt(lstEventos.Items.Count - 1);
        }
    }
}
