namespace Backend.Transferencias
{
    public class Interpretacao
    {
        public long Id { get; set; }

        // ==========================================
        // RELACIONAMENTO
        // ==========================================

        // ID da análise na tabela AnaliseSolo
        public int? AnaliseId { get; set; }

        // ID do usuário autenticado
        public string? UsuarioId { get; set; }


        // ==========================================
        // IDENTIFICAÇÃO
        // ==========================================

        public string? Cliente { get; set; }

        public string? Textura { get; set; }


        // ==========================================
        // MACRONUTRIENTES / CÁLCULOS
        // ==========================================

        // Potássio
        public double K { get; set; }

        public string? K_Interpretacao { get; set; }


        // CTC a pH 7
        public double CTCTpH7 { get; set; }

        public string? CTCTpH7_Interpretacao { get; set; }


        // Cálcio + Magnésio
        public double CaMg { get; set; }

        public string? CaMg_Interpretacao { get; set; }


        // Saturação por bases (V%)
        public double V { get; set; }

        public string? V_Interpretacao { get; set; }


        // Saturação por alumínio (m%)
        public double M { get; set; }

        public string? M_Interpretacao { get; set; }


        // Matéria orgânica
        public double MO { get; set; }

        public string? MO_Interpretacao { get; set; }


        // pH
        public double PH { get; set; }

        public string? PH_Interpretacao { get; set; }


        // ==========================================
        // FÓSFORO
        // ==========================================

        public double P_Irrigado { get; set; }

        public string? P_Irrigado_Interpretacao { get; set; }


        public double P_Sequeiro { get; set; }

        public string? P_Sequeiro_Interpretacao { get; set; }


        // Método utilizado para determinar o fósforo
        public string? MetodoP { get; set; }


        // ==========================================
        // ENXOFRE
        // ==========================================

        public double S { get; set; }

        public string? S_Interpretacao { get; set; }


        // ==========================================
        // MICRONUTRIENTES
        // ==========================================

        public double B { get; set; }

        public string? B_Interpretacao { get; set; }


        public double Cu { get; set; }

        public string? Cu_Interpretacao { get; set; }


        public double Mn { get; set; }

        public string? Mn_Interpretacao { get; set; }


        public double Zn { get; set; }

        public string? Zn_Interpretacao { get; set; }
    }
}