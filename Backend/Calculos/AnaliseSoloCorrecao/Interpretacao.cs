using Backend.Transferencias;

namespace Backend.CalcInterpAnal
{
    public class InterpretadorSolo
    {
        public Interpretacao Interpretar(AnaliseQuimica analise)
        {
            // ==========================================
            // TEXTURA DO SOLO
            // ==========================================

            string textura = TipoSolo(analise);


            // ==========================================
            // CÁLCULOS BÁSICOS
            // ==========================================

            double SB =
                (analise.K ?? 0) +
                (analise.Ca ?? 0) +
                (analise.Mg ?? 0) +
                (analise.Na ?? 0);

            double CTCt =
                SB + (analise.Al ?? 0);

            double CTCPH7 =
                SB + (analise.HAl ?? 0);

            double v = CTCPH7 != 0
                ? SB / CTCPH7 * 100
                : 0;

            double m = CTCt != 0
                ? (analise.Al ?? 0) / CTCt * 100
                : 0;

            double caMg =
                (analise.Ca ?? 0) +
                (analise.Mg ?? 0);


            // ==========================================
            // ESCOLHA DO FÓSFORO
            //
            // Se PMehlich > 0:
            //     usa PMehlich
            //
            // Caso contrário, se PResina > 0:
            //     usa PResina
            //
            // Se os dois forem 0:
            //     não interpreta fósforo
            // ==========================================

            double P = 0;

            string? metodoP = null;

            if ((analise.PMehlich ?? 0) > 0)
            {
                P = analise.PMehlich.Value;
                metodoP = "PMehlich";
            }
            else if ((analise.PResina ?? 0) > 0)
            {
                P = analise.PResina.Value;
                metodoP = "PResina";
            }


            // ==========================================
            // RESULTADO DA INTERPRETAÇÃO
            // ==========================================

            return new Interpretacao
            {
                // ======================================
                // IDENTIFICAÇÃO
                // ======================================

                Cliente = analise.cliente,

                Textura = textura,


                // ======================================
                // POTÁSSIO
                // ======================================

                K = analise.K ?? 0,

                K_Interpretacao =
                    KK(
                        CTCPH7,
                        analise.K ?? 0
                    ),


                // ======================================
                // CTC pH 7
                // ======================================

                CTCTpH7 = CTCPH7,

                CTCTpH7_Interpretacao =
                    CTCPH7R(
                        CTCPH7,
                        textura
                    ),


                // ======================================
                // CÁLCIO + MAGNÉSIO
                // ======================================

                CaMg = caMg,

                CaMg_Interpretacao =
                    CaMag(
                        analise.Ca ?? 0,
                        analise.Mg ?? 0
                    ),


                // ======================================
                // SATURAÇÃO POR BASES
                // ======================================

                V = v,

                V_Interpretacao =
                    VBase(v),


                // ======================================
                // SATURAÇÃO POR ALUMÍNIO
                // ======================================

                M = m,

                M_Interpretacao =
                    SatAlum(m),


                // ======================================
                // MATÉRIA ORGÂNICA
                // ======================================

                MO = analise.MO ?? 0,

                MO_Interpretacao =
                    MatOrganica(
                        (analise.MO ?? 0) / 10,
                        textura
                    ),


                // ======================================
                // pH
                // ======================================

                PH = analise.pHAgua ?? 0,

                PH_Interpretacao =
                    PHSolo(
                        analise.pHAgua ?? 0
                    ),


                // ======================================
                // FÓSFORO - IRRIGADO
                // ======================================

                P_Irrigado = P,

                P_Irrigado_Interpretacao =
                    P > 0
                        ? PIrrigado(
                            (int)(analise.Argila ?? 0) / 10,
                            P
                        )
                        : null,


                // ======================================
                // FÓSFORO - SEQUEIRO
                // ======================================

                P_Sequeiro = P,

                P_Sequeiro_Interpretacao =
                    P > 0
                        ? Psequeiro(
                            (int)(analise.Argila ?? 0) / 10,
                            P
                        )
                        : null,


                // ======================================
                // ENXOFRE
                // ======================================

                S = analise.S ?? 0,

                S_Interpretacao =
                    enxofre(
                        analise.S ?? 0
                    ),


                // ======================================
                // BORO
                // ======================================

                B = analise.B ?? 0,

                B_Interpretacao =
                    Boro(
                        analise.B ?? 0
                    ),


                // ======================================
                // COBRE
                // ======================================

                Cu = analise.Cu ?? 0,

                Cu_Interpretacao =
                    Cobre(
                        analise.Cu ?? 0
                    ),


                // ======================================
                // MANGANÊS
                // ======================================

                Mn = analise.Mn ?? 0,

                Mn_Interpretacao =
                    Manganes(
                        analise.Mn ?? 0
                    ),


                // ======================================
                // ZINCO
                // ======================================

                Zn = analise.Zn ?? 0,

                Zn_Interpretacao =
                    Zinco(
                        analise.Zn ?? 0
                    )
            };
        }


        // ==================================================
        // TEXTURA DO SOLO
        // ==================================================

        private string TipoSolo(AnaliseQuimica a)
        {
            int argila = (int)(a.Argila ?? 0) / 10;

            int silte = (int)(a.Silte ?? 0) / 10;

            int areia = (int)(a.Areia ?? 0) / 10;


            if (argila < 15 && areia > 70)
            {
                return "Arenosa";
            }

            else if (
                argila <= 40 &&
                areia >= 15 &&
                areia <= 94)
            {
                return "Media";
            }

            else if (
                argila > 40 &&
                argila <= 60 &&
                areia >= 18 &&
                areia <= 83)
            {
                return "Argilosa";
            }

            else if (
                argila > 60 &&
                areia >= 30 &&
                areia < 70)
            {
                return "Muito Argilosa";
            }

            else
            {
                return "Siltosa";
            }
        }


        // ==================================================
        // CTC pH 7
        // ==================================================

        private string CTCPH7R(double a, string solo)
        {
            if (solo == "Arenosa")
            {
                if (a < 3.2)
                    return "Baixa";

                else if (a <= 4)
                    return "Media";

                else if (a <= 6)
                    return "Adequada";

                else
                    return "Alta";
            }

            else if (
                solo == "Media" ||
                solo == "Siltosa")
            {
                if (a < 4.8)
                    return "Baixa";

                else if (a <= 6)
                    return "Media";

                else if (a <= 9)
                    return "Adequada";

                else
                    return "Alta";
            }

            else if (solo == "Argilosa")
            {
                if (a < 7.2)
                    return "Baixa";

                else if (a <= 9)
                    return "Media";

                else if (a <= 13.5)
                    return "Adequada";

                else
                    return "Alta";
            }

            else
            {
                if (a < 9.6)
                    return "Baixa";

                else if (a <= 12)
                    return "Media";

                else if (a <= 18)
                    return "Adequada";

                else
                    return "Alta";
            }
        }


        // ==================================================
        // SATURAÇÃO POR BASES
        // ==================================================

        private string VBase(double a)
        {
            if (a < 40)
                return "Baixa";

            else if (a <= 60)
                return "Adequada";

            else
                return "Alta";
        }


        // ==================================================
        // MATÉRIA ORGÂNICA
        // ==================================================

        private string MatOrganica(double a, string solo)
        {
            if (solo == "Arenosa")
            {
                if (a < 0.8)
                    return "Baixa";

                else if (a <= 1)
                    return "Media";

                else if (a <= 1.5)
                    return "Adequada";

                else
                    return "Alta";
            }

            else if (
                solo == "Media" ||
                solo == "Siltosa")
            {
                if (a < 1.6)
                    return "Baixa";

                else if (a <= 2)
                    return "Média";

                else if (a <= 3)
                    return "Adequada";

                else
                    return "Alta";
            }

            else if (solo == "Argilosa")
            {
                if (a < 2.4)
                    return "Baixa";

                else if (a <= 3)
                    return "Media";

                else if (a <= 4.5)
                    return "Adequada";

                else
                    return "Alta";
            }

            else
            {
                if (a < 2.8)
                    return "Baixa";

                else if (a <= 3.5)
                    return "Media";

                else if (a <= 5.2)
                    return "Adequada";

                else
                    return "Alta";
            }
        }


        // ==================================================
        // CÁLCIO + MAGNÉSIO
        // ==================================================

        private string CaMag(double a, double b)
        {
            if (a < 1.5 && b < 0.5)
                return "Baixo";

            else if (
                a >= 1.5 &&
                a <= 7 &&
                b >= 0.5 &&
                b <= 2)
            {
                return "Adequado";
            }

            else
            {
                return "Alto";
            }
        }


        // ==================================================
        // SATURAÇÃO POR ALUMÍNIO
        // ==================================================

        private string SatAlum(double a)
        {
            if (a < 20)
                return "Baixa";

            else if (a <= 60)
                return "Alta";

            else
                return "Muito Alta";
        }


        // ==================================================
        // pH
        // ==================================================

        private string PHSolo(double b)
        {
            if (b <= 4.4)
                return "Baixo";

            else if (b <= 4.8)
                return "Medio";

            else if (b <= 5.5)
                return "Adequado";

            else if (b <= 5.8)
                return "Adequado";

            else
                return "Muito Alto";
        }


        // ==================================================
        // POTÁSSIO
        // ==================================================

        private string KK(double a, double b)
        {
            if (a < 4)
            {
                if (b <= 15)
                    return "Baixo";

                else if (b <= 30)
                    return "Medio";

                else if (b <= 40)
                    return "Adequado";

                else
                    return "Alto";
            }

            else
            {
                if (b <= 25)
                    return "Baixo";

                else if (b <= 50)
                    return "Medio";

                else if (b <= 80)
                    return "Adequado";

                else
                    return "Alto";
            }
        }


        // ==================================================
        // FÓSFORO - SEQUEIRO
        // ==================================================

        private string Psequeiro(double a, double b)
        {
            if (a <= 15)
            {
                if (b <= 6)
                    return "Muito Baixo";

                else if (b <= 12)
                    return "Baixo";

                else if (b <= 18)
                    return "Medio";

                else if (b <= 25)
                    return "Adequado";

                else
                    return "Alto";
            }

            else if (a <= 35)
            {
                if (b <= 5)
                    return "Muito Baixo";

                else if (b <= 10)
                    return "Baixo";

                else if (b <= 15)
                    return "Medio";

                else if (b <= 20)
                    return "Adequado";

                else
                    return "Alto";
            }

            else if (a <= 60)
            {
                if (b <= 3)
                    return "Muito Baixo";

                else if (b <= 5)
                    return "Baixo";

                else if (b <= 8)
                    return "Medio";

                else if (b <= 12)
                    return "Adequado";

                else
                    return "Alto";
            }

            else
            {
                if (b <= 2)
                    return "Muito Baixo";

                else if (b <= 3)
                    return "Baixo";

                else if (b <= 4)
                    return "Medio";

                else if (b <= 6)
                    return "Adequado";

                else
                    return "Alto";
            }
        }


        // ==================================================
        // FÓSFORO - IRRIGADO
        // ==================================================

        private string PIrrigado(double a, double b)
        {
            if (a <= 15)
            {
                if (b <= 12)
                    return "Muito Baixo";

                else if (b <= 18)
                    return "Baixo";

                else if (b <= 25)
                    return "Medio";

                else if (b <= 40)
                    return "Adequado";

                else
                    return "Alto";
            }

            else if (a <= 35)
            {
                if (b <= 10)
                    return "Muito Baixo";

                else if (b <= 15)
                    return "Baixo";

                else if (b <= 20)
                    return "Medio";

                else if (b <= 30)
                    return "Adequado";

                else
                    return "Alto";
            }

            else if (a <= 60)
            {
                if (b <= 5)
                    return "Muito Baixo";

                else if (b <= 8)
                    return "Baixo";

                else if (b <= 12)
                    return "Medio";

                else if (b <= 18)
                    return "Adequado";

                else
                    return "Alto";
            }

            else
            {
                if (b <= 3)
                    return "Muito Baixo";

                else if (b <= 4)
                    return "Baixo";

                else if (b <= 6)
                    return "Medio";

                else if (b <= 9)
                    return "Adequado";

                else
                    return "Alto";
            }
        }


        // ==================================================
        // ENXOFRE
        // ==================================================

        private string enxofre(double a)
        {
            if (a <= 4)
                return "Baixo";

            else if (a <= 9)
                return "Medio";

            else
                return "Alto";
        }


        // ==================================================
        // BORO
        // ==================================================

        private string Boro(double a)
        {
            if (a < 0.2)
                return "Baixo";

            else if (a > 0.3 && a <= 0.5)
                return "Medio";

            else
                return "Alto";
        }


        // ==================================================
        // COBRE
        // ==================================================

        private string Cobre(double a)
        {
            if (a < 0.4)
                return "Baixo";

            else if (a >= 0.5 && a <= 0.8)
                return "Medio";

            else
                return "Alto";
        }


        // ==================================================
        // MANGANÊS
        // ==================================================

        private string Manganes(double a)
        {
            if (a < 1.9)
                return "Baixo";

            else if (a >= 2 && a <= 5)
                return "Medio";

            else
                return "Alto";
        }


        // ==================================================
        // ZINCO
        // ==================================================

        private string Zinco(double a)
        {
            if (a < 1)
                return "Baixo";

            else if (a >= 1.1 && a <= 1.6)
                return "Medio";

            else
                return "Alto";
        }
    }
}