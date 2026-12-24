Imports CoreIGVMovil.MonedasModels

Namespace Core

    Public Class ConversorMoneda
        Implements IConversorMoneda

        Public Function ConvertirAPrincipal(Monto As Decimal,
                                            MonedaOrigen As MonedaDb,
                                            MonedaPrincipal As MonedaDb) As Decimal Implements IConversorMoneda.ConvertirAPrincipal
            ValidarMoneda(MonedaOrigen, NameOf(MonedaOrigen))
            ValidarMoneda(MonedaPrincipal, NameOf(MonedaPrincipal))

            Dim exacto As Decimal = CalcularValorExactoEnPrincipal(Monto, MonedaOrigen)
            Return Math.Round(exacto, MonedaPrincipal.NumeroDecimales, MidpointRounding.AwayFromZero)
        End Function

        Public Function ConvertirDesdePrincipal(MontoPrincipal As Decimal,
                                                MonedaDestino As MonedaDb) As Decimal Implements IConversorMoneda.ConvertirDesdePrincipal
            ValidarMoneda(MonedaDestino, NameOf(MonedaDestino))

            Dim exacto As Decimal = CalcularValorExactoDesdePrincipal(MontoPrincipal, MonedaDestino)
            Return Math.Round(exacto, MonedaDestino.NumeroDecimales, MidpointRounding.AwayFromZero)
        End Function

        Public Function ConvertirEntreMonedas(Monto As Decimal,
                                              MonedaOrigen As MonedaDb,
                                              MonedaDestino As MonedaDb,
                                              MonedaPrincipal As MonedaDb) As Decimal Implements IConversorMoneda.ConvertirEntreMonedas
            ValidarMoneda(MonedaOrigen, NameOf(MonedaOrigen))
            ValidarMoneda(MonedaDestino, NameOf(MonedaDestino))
            ValidarMoneda(MonedaPrincipal, NameOf(MonedaPrincipal))

            If String.Equals(MonedaOrigen.CodigoMoneda.Trim(), MonedaDestino.CodigoMoneda.Trim(), StringComparison.OrdinalIgnoreCase) Then
                Return Math.Round(Monto, MonedaDestino.NumeroDecimales, MidpointRounding.AwayFromZero)
            End If

            Dim enPrincipalExacto As Decimal = CalcularValorExactoEnPrincipal(Monto, MonedaOrigen)
            Dim enDestinoExacto As Decimal = CalcularValorExactoDesdePrincipal(enPrincipalExacto, MonedaDestino)
            Return Math.Round(enDestinoExacto, MonedaDestino.NumeroDecimales, MidpointRounding.AwayFromZero)
        End Function

        Public Function CalcularSnapshotPago(MontoOriginal As Decimal,
                                             MonedaPago As MonedaDb,
                                             MonedaPrincipal As MonedaDb) As ResultadoConversionPago Implements IConversorMoneda.CalcularSnapshotPago
            ValidarMoneda(MonedaPago, NameOf(MonedaPago))
            ValidarMoneda(MonedaPrincipal, NameOf(MonedaPrincipal))

            Dim montoOriginalRedondeado As Decimal = Math.Round(MontoOriginal, MonedaPago.NumeroDecimales, MidpointRounding.AwayFromZero)
            Dim montoPrincipal As Decimal = ConvertirAPrincipal(montoOriginalRedondeado, MonedaPago, MonedaPrincipal)

            Return New ResultadoConversionPago With {
                .CodigoMonedaOrigen = MonedaPago.CodigoMoneda.Trim(),
                .CodigoMonedaPrincipal = MonedaPrincipal.CodigoMoneda.Trim(),
                .MontoOriginal = montoOriginalRedondeado,
                .FactorCambioAplicado = MonedaPago.FactorCambio,
                .OperacionAplicada = NormalizarOperacion(MonedaPago.OperacionHaciaPrincipal),
                .MontoEnPrincipal = montoPrincipal
            }
        End Function

        Private Shared Function CalcularValorExactoEnPrincipal(Monto As Decimal, MonedaOrigen As MonedaDb) As Decimal
            If MonedaOrigen.EsPrincipal Then
                Return Monto
            End If

            Dim op As String = NormalizarOperacion(MonedaOrigen.OperacionHaciaPrincipal)
            If op = "M" Then
                Return Monto * MonedaOrigen.FactorCambio
            End If

            Return Monto / MonedaOrigen.FactorCambio
        End Function

        Private Shared Function CalcularValorExactoDesdePrincipal(MontoPrincipal As Decimal, MonedaDestino As MonedaDb) As Decimal
            If MonedaDestino.EsPrincipal Then
                Return MontoPrincipal
            End If

            Dim op As String = NormalizarOperacion(MonedaDestino.OperacionHaciaPrincipal)
            If op = "M" Then
                Return MontoPrincipal / MonedaDestino.FactorCambio
            End If

            Return MontoPrincipal * MonedaDestino.FactorCambio
        End Function

        Private Shared Function NormalizarOperacion(Operacion As String) As String
            Dim op As String = If(Operacion, "M").Trim().ToUpperInvariant()
            If op <> "M" AndAlso op <> "D" Then
                Throw New InvalidOperationException($"La operación de conversión '{Operacion}' no es válida.")
            End If
            Return op
        End Function

        Private Shared Sub ValidarMoneda(Moneda As MonedaDb, NombreParametro As String)
            If Moneda Is Nothing Then
                Throw New ArgumentNullException(NombreParametro, "La moneda es obligatoria para realizar la conversión.")
            End If
            If Moneda.FactorCambio <= 0D Then
                Throw New InvalidOperationException($"La moneda '{Moneda.CodigoMoneda}' tiene un factor de cambio inválido.")
            End If
        End Sub
        Public Function ResolverMonedaPorCodigoErp(CodigoErp As String,
                                                 Configuracion As PaqueteConfiguracionMonedas) As MonedaDb Implements IConversorMoneda.ResolverMonedaPorCodigoErp
            If Configuracion Is Nothing OrElse Configuracion.MonedasActivas Is Nothing OrElse Configuracion.MonedasActivas.Count = 0 Then
                Return Nothing
            End If

            Dim codigoLimpio As String = If(CodigoErp, String.Empty).Trim()

            If String.IsNullOrWhiteSpace(codigoLimpio) Then
                Return Configuracion.MonedaPrincipal
            End If

            If Configuracion.AliasErpActivos IsNot Nothing Then
                Dim aliasEncontrado = Configuracion.AliasErpActivos.FirstOrDefault(
                    Function(a) a IsNot Nothing AndAlso
                                a.IsActivo AndAlso
                                String.Equals(If(a.CodigoErp, String.Empty).Trim(), codigoLimpio, StringComparison.OrdinalIgnoreCase))

                If aliasEncontrado IsNot Nothing Then
                    Dim monedaPorAlias = Configuracion.MonedasActivas.FirstOrDefault(
                        Function(m) m IsNot Nothing AndAlso
                                    m.IsActivo AndAlso
                                    String.Equals(If(m.CodigoMoneda, String.Empty).Trim(), aliasEncontrado.CodigoMoneda.Trim(), StringComparison.OrdinalIgnoreCase))

                    If monedaPorAlias IsNot Nothing Then
                        Return monedaPorAlias
                    End If
                End If
            End If

            Return Configuracion.MonedasActivas.FirstOrDefault(
                Function(m) m IsNot Nothing AndAlso
                            m.IsActivo AndAlso
                            (String.Equals(If(m.CodigoErp, String.Empty).Trim(), codigoLimpio, StringComparison.OrdinalIgnoreCase) OrElse
                             String.Equals(If(m.CodigoMoneda, String.Empty).Trim(), codigoLimpio, StringComparison.OrdinalIgnoreCase)))
        End Function

        Public Function ConvertirPrecioProductoAPrincipal(PrecioOrigen As Decimal,
                                                          CodigoMonedaErp As String,
                                                          Configuracion As PaqueteConfiguracionMonedas) As ResultadoConversionPrecioProducto Implements IConversorMoneda.ConvertirPrecioProductoAPrincipal
            Dim codigoRecibido As String = If(CodigoMonedaErp, String.Empty).Trim()

            If Configuracion Is Nothing OrElse Configuracion.MonedaPrincipal Is Nothing Then
                Return New ResultadoConversionPrecioProducto With {
                    .MonedaReconocida = False,
                    .CodigoErpRecibido = codigoRecibido,
                    .PrecioOrigen = PrecioOrigen,
                    .MensajeError = "No existe una moneda principal activa configurada en el sistema."
                }
            End If

            Dim monedaOrigen = ResolverMonedaPorCodigoErp(codigoRecibido, Configuracion)
            If monedaOrigen Is Nothing Then
                Return New ResultadoConversionPrecioProducto With {
                    .MonedaReconocida = False,
                    .CodigoErpRecibido = codigoRecibido,
                    .PrecioOrigen = PrecioOrigen,
                    .MensajeError = $"El código de moneda '{codigoRecibido}' no está activo o mapeado en MON_MONEDA_ALIAS_ERP."
                }
            End If

            Dim principal = Configuracion.MonedaPrincipal
            Dim precioOrigenRedondeado As Decimal = Math.Round(PrecioOrigen, monedaOrigen.NumeroDecimales, MidpointRounding.AwayFromZero)
            Dim precioEnPrincipal As Decimal = ConvertirAPrincipal(precioOrigenRedondeado, monedaOrigen, principal)

            Return New ResultadoConversionPrecioProducto With {
                .MonedaReconocida = True,
                .EsMismaMonedaPrincipal = monedaOrigen.EsPrincipal,
                .CodigoErpRecibido = codigoRecibido,
                .CodigoMonedaOrigen = monedaOrigen.CodigoMoneda.Trim(),
                .SimboloMonedaOrigen = monedaOrigen.Simbolo.Trim(),
                .NumeroDecimalesOrigen = monedaOrigen.NumeroDecimales,
                .PrecioOrigen = precioOrigenRedondeado,
                .FactorCambioAplicado = monedaOrigen.FactorCambio,
                .OperacionAplicada = NormalizarOperacion(monedaOrigen.OperacionHaciaPrincipal),
                .PrecioEnPrincipal = precioEnPrincipal,
                .MensajeError = String.Empty
            }
        End Function

    End Class

End Namespace