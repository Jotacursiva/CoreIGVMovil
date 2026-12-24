Imports System.Linq
Imports CoreIGVMovil.VentaModels

Namespace Core

    Public Class CalculadoraPrecioVenta
        Implements ICalculadoraPrecioVenta

        Public Function SeleccionarCostoSegunPolitica(Producto As ProductoBusquedaLocal,
                                                      Politica As PoliticaPrecioDb) As Decimal Implements ICalculadoraPrecioVenta.SeleccionarCostoSegunPolitica
            If Producto Is Nothing Then Return 0D

            Dim campo As String = If(Politica?.CampoCosto, PoliticasPrecioConstantes.CostoReposicion).Trim()

            If String.Equals(campo, PoliticasPrecioConstantes.CostoActual, StringComparison.OrdinalIgnoreCase) Then
                Return Producto.CostoActOrigen
            End If

            If String.Equals(campo, PoliticasPrecioConstantes.CostoPromedio, StringComparison.OrdinalIgnoreCase) Then
                Return Producto.CostoProOrigen
            End If

            If String.Equals(campo, PoliticasPrecioConstantes.CostoAnterior, StringComparison.OrdinalIgnoreCase) Then
                Return Producto.CostoAntOrigen
            End If

            Return Producto.CostoRepOrigen
        End Function

        Public Function ResolverPorcentajeMinimoDepartamento(CodigoDepartamento As String,
                                                             Config As PaquetePoliticaPrecios) As Decimal Implements ICalculadoraPrecioVenta.ResolverPorcentajeMinimoDepartamento
            Dim defecto As Decimal = If(Config?.PoliticaActiva IsNot Nothing,
                                        Config.PoliticaActiva.PorcentajeMinimoPorDefecto,
                                        0D)

            If Config Is Nothing OrElse Config.Departamentos Is Nothing OrElse String.IsNullOrWhiteSpace(CodigoDepartamento) Then
                Return Math.Max(0D, defecto)
            End If

            Dim codLimpio As String = CodigoDepartamento.Trim()
            Dim encontrado = Config.Departamentos.FirstOrDefault(
                Function(d) d IsNot Nothing AndAlso
                            d.IsActivo AndAlso
                            String.Equals(If(d.CodigoDepartamento, String.Empty).Trim(), codLimpio, StringComparison.OrdinalIgnoreCase))

            If encontrado IsNot Nothing Then
                Return Math.Max(0D, encontrado.PorcentajeMinimo)
            End If

            Return Math.Max(0D, defecto)
        End Function

        Public Function CalcularPrecioDesdePorcentaje(CostoBase As Decimal,
                                                      Porcentaje As Decimal,
                                                      Politica As PoliticaPrecioDb,
                                                      Decimales As Integer) As Decimal Implements ICalculadoraPrecioVenta.CalcularPrecioDesdePorcentaje
            If CostoBase <= 0D Then Return 0D

            Dim formula As String = NormalizarFormula(Politica?.FormulaCalculo)
            Dim decimalesSeguros As Integer = Math.Max(0, Math.Min(6, Decimales))
            Dim precioExacto As Decimal

            If formula = PoliticasPrecioConstantes.FormulaMargenBruto Then
                If Porcentaje >= 100D Then
                    Throw New InvalidOperationException("En la política de margen bruto el porcentaje debe ser menor a 100%.")
                End If
                Dim divisor As Decimal = 1D - (Porcentaje / 100D)
                precioExacto = CostoBase / divisor
            Else
                Dim factor As Decimal = 1D + (Porcentaje / 100D)
                precioExacto = CostoBase * factor
            End If

            Return Math.Round(precioExacto, decimalesSeguros, MidpointRounding.AwayFromZero)
        End Function

        Public Function CalcularPorcentajeDesdePrecio(CostoBase As Decimal,
                                                      PrecioVenta As Decimal,
                                                      Politica As PoliticaPrecioDb) As Decimal Implements ICalculadoraPrecioVenta.CalcularPorcentajeDesdePrecio
            If CostoBase <= 0D OrElse PrecioVenta <= 0D Then Return 0D

            Dim formula As String = NormalizarFormula(Politica?.FormulaCalculo)
            Dim porcentajeExacto As Decimal

            If formula = PoliticasPrecioConstantes.FormulaMargenBruto Then
                porcentajeExacto = (1D - (CostoBase / PrecioVenta)) * 100D
            Else
                porcentajeExacto = ((PrecioVenta / CostoBase) - 1D) * 100D
            End If

            Return Math.Round(porcentajeExacto, 2, MidpointRounding.AwayFromZero)
        End Function

        Public Function EvaluarPorcentajeVenta(CostoBasePrincipal As Decimal,
                                               PorcentajeSolicitado As Decimal,
                                               CodigoDepartamento As String,
                                               Config As PaquetePoliticaPrecios,
                                               DecimalesPrincipal As Integer) As ResultadoCalculoPrecio Implements ICalculadoraPrecioVenta.EvaluarPorcentajeVenta
            Dim politica As PoliticaPrecioDb = If(Config?.PoliticaActiva, New PoliticaPrecioDb())
            Dim formula As String = NormalizarFormula(politica.FormulaCalculo)
            Dim porcentajeMinimo As Decimal = ResolverPorcentajeMinimoDepartamento(CodigoDepartamento, Config)
            Dim porcentajeRedondeado As Decimal = Math.Round(PorcentajeSolicitado, 2, MidpointRounding.AwayFromZero)

            If CostoBasePrincipal <= 0D Then
                Return New ResultadoCalculoPrecio With {
                    .EsValido = False,
                    .FormulaAplicada = formula,
                    .CostoBasePrincipal = CostoBasePrincipal,
                    .PorcentajeMinimoPermitido = porcentajeMinimo,
                    .PorcentajeAplicado = porcentajeRedondeado,
                    .MensajeError = $"El producto no posee un costo válido ({politica.CampoCosto} = 0). No se puede calcular el precio por porcentaje."
                }
            End If

            If porcentajeRedondeado < 0D Then
                Return New ResultadoCalculoPrecio With {
                    .EsValido = False,
                    .FormulaAplicada = formula,
                    .CostoBasePrincipal = CostoBasePrincipal,
                    .PorcentajeMinimoPermitido = porcentajeMinimo,
                    .PorcentajeAplicado = porcentajeRedondeado,
                    .MensajeError = "El porcentaje de ganancia no puede ser negativo."
                }
            End If

            If formula = PoliticasPrecioConstantes.FormulaMargenBruto AndAlso porcentajeRedondeado >= 100D Then
                Return New ResultadoCalculoPrecio With {
                    .EsValido = False,
                    .FormulaAplicada = formula,
                    .CostoBasePrincipal = CostoBasePrincipal,
                    .PorcentajeMinimoPermitido = porcentajeMinimo,
                    .PorcentajeAplicado = porcentajeRedondeado,
                    .MensajeError = "Bajo la política de margen bruto el porcentaje debe ser menor a 100%."
                }
            End If

            Dim precioMinimo As Decimal = CalcularPrecioDesdePorcentaje(CostoBasePrincipal, porcentajeMinimo, politica, DecimalesPrincipal)
            Dim precioCalculado As Decimal = CalcularPrecioDesdePorcentaje(CostoBasePrincipal, porcentajeRedondeado, politica, DecimalesPrincipal)
            Dim factor As Decimal = If(formula = PoliticasPrecioConstantes.FormulaMargenBruto,
                                       Math.Round(1D / (1D - (porcentajeRedondeado / 100D)), 4, MidpointRounding.AwayFromZero),
                                       Math.Round(1D + (porcentajeRedondeado / 100D), 4, MidpointRounding.AwayFromZero))

            If porcentajeRedondeado < porcentajeMinimo Then
                Dim etiquetaDepto As String = If(String.IsNullOrWhiteSpace(CodigoDepartamento), "general", CodigoDepartamento.Trim())
                Return New ResultadoCalculoPrecio With {
                    .EsValido = False,
                    .FormulaAplicada = formula,
                    .CostoBasePrincipal = CostoBasePrincipal,
                    .PorcentajeMinimoPermitido = porcentajeMinimo,
                    .PorcentajeAplicado = porcentajeRedondeado,
                    .FactorMultiplicador = factor,
                    .PrecioMinimoPermitido = precioMinimo,
                    .PrecioCalculado = precioCalculado,
                    .MensajeError = $"El porcentaje ({porcentajeRedondeado:N2}%) no puede ser menor al mínimo del departamento '{etiquetaDepto}' ({porcentajeMinimo:N2}%)."
                }
            End If

            Return New ResultadoCalculoPrecio With {
                .EsValido = True,
                .FormulaAplicada = formula,
                .CostoBasePrincipal = CostoBasePrincipal,
                .PorcentajeMinimoPermitido = porcentajeMinimo,
                .PorcentajeAplicado = porcentajeRedondeado,
                .FactorMultiplicador = factor,
                .PrecioMinimoPermitido = precioMinimo,
                .PrecioCalculado = precioCalculado,
                .MensajeError = String.Empty
            }
        End Function

        Private Shared Function NormalizarFormula(Formula As String) As String
            Dim limpia As String = If(Formula, PoliticasPrecioConstantes.FormulaMultiplicador).Trim().ToUpperInvariant()
            If limpia = PoliticasPrecioConstantes.FormulaMargenBruto Then
                Return PoliticasPrecioConstantes.FormulaMargenBruto
            End If
            Return PoliticasPrecioConstantes.FormulaMultiplicador
        End Function
        Public Function EvaluarPrecioVenta(CostoBasePrincipal As Decimal,
                                          PrecioSolicitadoPrincipal As Decimal,
                                          CodigoDepartamento As String,
                                          Config As PaquetePoliticaPrecios,
                                          DecimalesPrincipal As Integer,
                                          Optional SimboloMoneda As String = "") As ResultadoCalculoPrecio Implements ICalculadoraPrecioVenta.EvaluarPrecioVenta
            Dim politica As PoliticaPrecioDb = If(Config?.PoliticaActiva, New PoliticaPrecioDb())
            Dim formula As String = NormalizarFormula(politica.FormulaCalculo)
            Dim decimalesSeguros As Integer = Math.Max(0, Math.Min(6, DecimalesPrincipal))
            Dim porcentajeMinimo As Decimal = ResolverPorcentajeMinimoDepartamento(CodigoDepartamento, Config)
            Dim precioRedondeado As Decimal = Math.Round(PrecioSolicitadoPrincipal, decimalesSeguros, MidpointRounding.AwayFromZero)
            Dim prefijoMoneda As String = If(String.IsNullOrWhiteSpace(SimboloMoneda), String.Empty, $"{SimboloMoneda.Trim()} ")

            If precioRedondeado <= 0D Then
                Return New ResultadoCalculoPrecio With {
                    .EsValido = False,
                    .FormulaAplicada = formula,
                    .CostoBasePrincipal = CostoBasePrincipal,
                    .PorcentajeMinimoPermitido = porcentajeMinimo,
                    .PrecioCalculado = precioRedondeado,
                    .MensajeError = "El precio de venta debe ser mayor a cero."
                }
            End If

            If CostoBasePrincipal <= 0D Then
                If politica.BloquearSiCostoCero Then
                    Return New ResultadoCalculoPrecio With {
                        .EsValido = False,
                        .FormulaAplicada = formula,
                        .CostoBasePrincipal = 0D,
                        .PorcentajeMinimoPermitido = porcentajeMinimo,
                        .PrecioCalculado = precioRedondeado,
                        .MensajeError = "Este producto no permite modificación manual de precio."
                    }
                End If

                Return New ResultadoCalculoPrecio With {
                    .EsValido = True,
                    .FormulaAplicada = formula,
                    .CostoBasePrincipal = 0D,
                    .PorcentajeMinimoPermitido = porcentajeMinimo,
                    .PorcentajeAplicado = 0D,
                    .PrecioMinimoPermitido = 0D,
                    .PrecioCalculado = precioRedondeado,
                    .MensajeError = String.Empty
                }
            End If

            Dim precioMinimo As Decimal = CalcularPrecioDesdePorcentaje(CostoBasePrincipal, porcentajeMinimo, politica, decimalesSeguros)
            Dim porcentajeReal As Decimal = CalcularPorcentajeDesdePrecio(CostoBasePrincipal, precioRedondeado, politica)

            If precioRedondeado < precioMinimo Then
                Return New ResultadoCalculoPrecio With {
                    .EsValido = False,
                    .FormulaAplicada = formula,
                    .CostoBasePrincipal = CostoBasePrincipal,
                    .PorcentajeMinimoPermitido = porcentajeMinimo,
                    .PorcentajeAplicado = porcentajeReal,
                    .PrecioMinimoPermitido = precioMinimo,
                    .PrecioCalculado = precioRedondeado,
                    .MensajeError = $"El precio ingresado ({prefijoMoneda}{precioRedondeado:N2}) está por debajo del mínimo autorizado ({prefijoMoneda}{precioMinimo:N2})."
                }
            End If

            Return New ResultadoCalculoPrecio With {
                .EsValido = True,
                .FormulaAplicada = formula,
                .CostoBasePrincipal = CostoBasePrincipal,
                .PorcentajeMinimoPermitido = porcentajeMinimo,
                .PorcentajeAplicado = porcentajeReal,
                .PrecioMinimoPermitido = precioMinimo,
                .PrecioCalculado = precioRedondeado,
                .MensajeError = String.Empty
            }
        End Function

    End Class

End Namespace