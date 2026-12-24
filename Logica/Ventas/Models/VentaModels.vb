Imports System.Globalization
Imports CoreIGVMovil.Core

Namespace VentaModels

    Public NotInheritable Class PoliticasPrecioConstantes
        Private Sub New()
        End Sub

        Public Const FormulaMultiplicador As String = "MULTIPLICADOR"
        Public Const FormulaMargenBruto As String = "MARGEN_BRUTO"

        Public Const CostoReposicion As String = "n_CostoRep"
        Public Const CostoActual As String = "n_CostoAct"
        Public Const CostoPromedio As String = "n_CostoPro"
        Public Const CostoAnterior As String = "n_CostoAnt"
    End Class

    Public Class PoliticaPrecioDb
        Public Property IdPolitica As Integer
        Public Property ClavePolitica As String = String.Empty
        Public Property Descripcion As String = String.Empty
        Public Property FormulaCalculo As String = PoliticasPrecioConstantes.FormulaMultiplicador
        Public Property CampoCosto As String = PoliticasPrecioConstantes.CostoReposicion
        Public Property PorcentajeMinimoPorDefecto As Decimal = 20D
        Public Property BloquearSiCostoCero As Boolean = True
        Public Property IsActivo As Boolean = True
    End Class

    Public Class DepartamentoPorcentajeDb
        Public Property CodigoDepartamento As String = String.Empty
        Public Property Descripcion As String = String.Empty
        Public Property PorcentajeMinimo As Decimal
        Public Property PorcentajeSugerido As Decimal?
        Public Property IsActivo As Boolean = True
    End Class

    Public Class PaquetePoliticaPrecios
        Public Property PoliticaActiva As PoliticaPrecioDb = New PoliticaPrecioDb()
        Public Property Departamentos As List(Of DepartamentoPorcentajeDb) = New List(Of DepartamentoPorcentajeDb)()
    End Class

    Public Class ResultadoCalculoPrecio
        Public Property EsValido As Boolean
        Public Property FormulaAplicada As String = PoliticasPrecioConstantes.FormulaMultiplicador
        Public Property CostoBasePrincipal As Decimal
        Public Property PorcentajeMinimoPermitido As Decimal
        Public Property PorcentajeAplicado As Decimal
        Public Property FactorMultiplicador As Decimal
        Public Property PrecioMinimoPermitido As Decimal
        Public Property PrecioCalculado As Decimal
        Public Property MensajeError As String = String.Empty
    End Class

    Public Class OpcionMonedaVisual
        Inherits VMBASE

        Public Property CodigoMoneda As String = String.Empty
        Public Property Descripcion As String = String.Empty
        Public Property Simbolo As String = String.Empty
        Public Property NumeroDecimales As Integer = 2
        Public Property EsPrincipalSistema As Boolean

        Private _esSeleccionada As Boolean
        Public Property EsSeleccionada As Boolean
            Get
                Return _esSeleccionada
            End Get
            Set(value As Boolean)
                SetProperty(_esSeleccionada, value, NameOf(EsSeleccionada))
            End Set
        End Property

        Public ReadOnly Property EtiquetaBoton As String
            Get
                If String.Equals(Descripcion.Trim(), Simbolo.Trim(), StringComparison.OrdinalIgnoreCase) Then
                    Return Descripcion.Trim()
                End If
                Return $"{Descripcion.Trim()} ({Simbolo.Trim()})"
            End Get
        End Property
    End Class

    Public Class ProductoBusquedaLocal
        Inherits VMBASE

        Public Property Codigo As String = String.Empty
        Public Property CodigoFabricante As String = String.Empty
        Public Property CodigoAlterno As String = String.Empty
        Public Property CodigoDepartamento As String = String.Empty
        Public Property Descripcion As String = String.Empty
        Public Property Marca As String = String.Empty
        Public Property Presentacion As String = String.Empty
        Public Property PrecioUnitarioOrigen As Decimal
        Public Property CostoRepOrigen As Decimal
        Public Property CostoActOrigen As Decimal
        Public Property CostoProOrigen As Decimal
        Public Property CostoAntOrigen As Decimal
        Public Property CostoPoliticaOrigen As Decimal
        Public Property CostoPoliticaPrincipal As Decimal
        Public Property PorcentajeMinimoDepartamento As Decimal
        Public Property PorcentajeGananciaActual As Decimal
        Public Property CodigoMonedaProducto As String = String.Empty
        Public Property CodigoMonedaResuelta As String = String.Empty
        Public Property SimboloMonedaOrigen As String = String.Empty
        Public Property NumeroDecimalesOrigen As Integer = 2
        Public Property MonedaOrigenReconocida As Boolean = True
        Public Property EsMonedaOrigenDistinta As Boolean = False
        Public Property MensajeMonedaError As String = String.Empty
        Public Property PrecioUnitarioPrincipal As Decimal
        Public Property PorcentajeImpuesto As Decimal
        Public Property ExistenciaDisponible As Decimal
        Public Property SimboloPrincipal As String = String.Empty

        Public Property CodigoMonedaVisual As String = String.Empty
        Public Property SimboloVisual As String = String.Empty
        Public Property NumeroDecimalesVisual As Integer = 2
        Public Property PrecioUnitarioVisual As Decimal

        Public ReadOnly Property TieneCodigoAlterno As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(CodigoAlterno)
            End Get
        End Property

        Public ReadOnly Property CodigoAlternoTexto As String
            Get
                If String.IsNullOrWhiteSpace(CodigoAlterno) Then Return String.Empty
                Return $"Alt: {CodigoAlterno}"
            End Get
        End Property

        Public ReadOnly Property MostrarPrecioOrigen As Boolean
            Get
                If Not MonedaOrigenReconocida OrElse String.IsNullOrWhiteSpace(CodigoMonedaResuelta) Then
                    Return False
                End If

                Dim monedaActual As String = If(String.IsNullOrWhiteSpace(CodigoMonedaVisual), CodigoMonedaResuelta, CodigoMonedaVisual)
                Return Not String.Equals(CodigoMonedaResuelta.Trim(), monedaActual.Trim(), StringComparison.OrdinalIgnoreCase)
            End Get
        End Property

        Public ReadOnly Property PrecioOrigenTexto As String
            Get
                If Not MostrarPrecioOrigen Then Return String.Empty
                Dim fmt As String = $"N{Math.Max(0, Math.Min(6, NumeroDecimalesOrigen))}"
                Return $"Orig: {SimboloMonedaOrigen} {PrecioUnitarioOrigen.ToString(fmt, CultureInfo.InvariantCulture)}"
            End Get
        End Property

        Public ReadOnly Property PrecioFormateado As String
            Get
                If Not MonedaOrigenReconocida Then
                    Return $"Moneda '{CodigoMonedaProducto}' no válida"
                End If
                Dim simbolo As String = If(String.IsNullOrWhiteSpace(SimboloVisual), SimboloPrincipal, SimboloVisual)
                Dim fmt As String = $"N{Math.Max(0, Math.Min(6, NumeroDecimalesVisual))}"
                Return $"{simbolo} {PrecioUnitarioVisual.ToString(fmt, CultureInfo.InvariantCulture)}"
            End Get
        End Property

        Public ReadOnly Property ExistenciaTexto As String
            Get
                Return $"Disp: {ExistenciaDisponible.ToString("N2", CultureInfo.InvariantCulture)}"
            End Get
        End Property

        Public Sub ActualizarVistaMoneda(CodigoMoneda As String,
                                         Simbolo As String,
                                         Decimales As Integer,
                                         PrecioVisual As Decimal)
            CodigoMonedaVisual = If(CodigoMoneda, String.Empty).Trim()
            SimboloVisual = If(Simbolo, String.Empty).Trim()
            NumeroDecimalesVisual = Math.Max(0, Math.Min(6, Decimales))
            PrecioUnitarioVisual = Math.Round(PrecioVisual, NumeroDecimalesVisual, MidpointRounding.AwayFromZero)
            OnPropertyChanged(NameOf(PrecioFormateado))
            OnPropertyChanged(NameOf(MostrarPrecioOrigen))
            OnPropertyChanged(NameOf(PrecioOrigenTexto))
        End Sub
    End Class

    Public Class ClienteVentaDb
        Public Property Cedula As String = String.Empty
        Public Property Nombre As String = String.Empty
        Public Property Telefono As String = String.Empty
        Public Property Direccion As String = String.Empty
        Public Property SaldoCreditoPrincipal As Decimal
        Public Property UltimoCredito As DateTime?
    End Class

    Public Class ResumenMonedaVenta
        Public Property CodigoMoneda As String = String.Empty
        Public Property Descripcion As String = String.Empty
        Public Property Simbolo As String = String.Empty
        Public Property EsPrincipal As Boolean
        Public Property FactorCambio As Decimal
        Public Property OperacionHaciaPrincipal As String = "M"
        Public Property NumeroDecimales As Integer = 2
        Public Property TotalEquivalente As Decimal

        Public ReadOnly Property TotalFormateado As String
            Get
                Dim formato As String = $"N{Math.Max(0, Math.Min(6, NumeroDecimales))}"
                Return $"{Simbolo} {TotalEquivalente.ToString(formato, CultureInfo.InvariantCulture)}"
            End Get
        End Property

        Public ReadOnly Property TasaTexto As String
            Get
                If EsPrincipal Then Return "Moneda Base del Sistema"
                Return $"Tasa: {FactorCambio.ToString("N4", CultureInfo.InvariantCulture)}"
            End Get
        End Property
    End Class

    Public Class ItemCarritoVenta
        Inherits VMBASE

        Private _numeroLinea As Integer
        Public Property NumeroLinea As Integer
            Get
                Return _numeroLinea
            End Get
            Set(value As Integer)
                SetProperty(_numeroLinea, value, NameOf(NumeroLinea))
            End Set
        End Property

        Public Property CodigoProducto As String = String.Empty
        Public Property CodigoDepartamento As String = String.Empty
        Public Property DescripcionProducto As String = String.Empty
        Public Property Marca As String = String.Empty
        Public Property Presentacion As String = String.Empty
        Public Property ExistenciaDisponible As Decimal
        Public Property PorcentajeImpuesto As Decimal
        Public Property SimboloPrincipal As String = String.Empty

        Public Property CodigoMonedaProductoErp As String = String.Empty
        Public Property CodigoMonedaOrigen As String = String.Empty
        Public Property SimboloMonedaOrigen As String = String.Empty
        Public Property NumeroDecimalesOrigen As Integer = 2
        Public Property PrecioUnitarioOrigen As Decimal
        Public Property CostoPoliticaOrigen As Decimal
        Public Property CostoPoliticaPrincipal As Decimal
        Public Property PrecioListaPrincipal As Decimal
        Public Property PorcentajeMinimoDepartamento As Decimal
        Public Property PorcentajeGananciaAplicado As Decimal
        Public Property FormulaPoliticaAplicada As String = PoliticasPrecioConstantes.FormulaMultiplicador
        Public Property EsMonedaOrigenDistinta As Boolean

        Private _codigoMonedaVisual As String = String.Empty
        Public Property CodigoMonedaVisual As String
            Get
                Return _codigoMonedaVisual
            End Get
            Private Set(value As String)
                SetProperty(_codigoMonedaVisual, value, NameOf(CodigoMonedaVisual))
            End Set
        End Property

        Private _simboloVisual As String = String.Empty
        Public Property SimboloVisual As String
            Get
                Return _simboloVisual
            End Get
            Private Set(value As String)
                SetProperty(_simboloVisual, value, NameOf(SimboloVisual))
            End Set
        End Property

        Private _numeroDecimalesVisual As Integer = 2
        Public Property NumeroDecimalesVisual As Integer
            Get
                Return _numeroDecimalesVisual
            End Get
            Private Set(value As Integer)
                SetProperty(_numeroDecimalesVisual, value, NameOf(NumeroDecimalesVisual))
            End Set
        End Property

        Private _precioUnitarioVisual As Decimal
        Public Property PrecioUnitarioVisual As Decimal
            Get
                Return _precioUnitarioVisual
            End Get
            Private Set(value As Decimal)
                SetProperty(_precioUnitarioVisual, value, NameOf(PrecioUnitarioVisual))
            End Set
        End Property

        Private _totalLineaVisual As Decimal
        Public Property TotalLineaVisual As Decimal
            Get
                Return _totalLineaVisual
            End Get
            Private Set(value As Decimal)
                SetProperty(_totalLineaVisual, value, NameOf(TotalLineaVisual))
            End Set
        End Property

        Private _precioEditadoManualmente As Boolean = False
        Public Property PrecioEditadoManualmente As Boolean
            Get
                Return _precioEditadoManualmente
            End Get
            Set(value As Boolean)
                SetProperty(_precioEditadoManualmente, value, NameOf(PrecioEditadoManualmente))
                OnPropertyChanged(NameOf(MostrarPrecioOrigen))
                OnPropertyChanged(NameOf(PrecioOrigenTexto))
            End Set
        End Property

        Private _cantidad As Decimal = 1D
        Public Property Cantidad As Decimal
            Get
                Return _cantidad
            End Get
            Set(value As Decimal)
                Dim limpio As Decimal = If(value <= 0D, 1D, Math.Round(value, 4, MidpointRounding.AwayFromZero))
                SetProperty(_cantidad, limpio, NameOf(Cantidad))
                RecalcularLinea()
                OnPropertyChanged(NameOf(CantidadFormateada))
            End Set
        End Property

        Public ReadOnly Property CantidadFormateada As String
            Get
                If Cantidad = Math.Truncate(Cantidad) Then
                    Return Cantidad.ToString("N0", CultureInfo.InvariantCulture)
                End If
                Return Cantidad.ToString("N2", CultureInfo.InvariantCulture)
            End Get
        End Property

        Private _precioUnitarioPrincipal As Decimal
        Public Property PrecioUnitarioPrincipal As Decimal
            Get
                Return _precioUnitarioPrincipal
            End Get
            Set(value As Decimal)
                Dim limpio As Decimal = If(value < 0D, 0D, Math.Round(value, 4, MidpointRounding.AwayFromZero))
                SetProperty(_precioUnitarioPrincipal, limpio, NameOf(PrecioUnitarioPrincipal))
                RecalcularLinea()
            End Set
        End Property

        Private _precioEdicionTexto As String = String.Empty
        Public Property PrecioEdicionTexto As String
            Get
                Return _precioEdicionTexto
            End Get
            Set(value As String)
                SetProperty(_precioEdicionTexto, value, NameOf(PrecioEdicionTexto))
            End Set
        End Property

        Private _subtotalPrincipal As Decimal
        Public Property SubtotalPrincipal As Decimal
            Get
                Return _subtotalPrincipal
            End Get
            Private Set(value As Decimal)
                SetProperty(_subtotalPrincipal, value, NameOf(SubtotalPrincipal))
            End Set
        End Property

        Private _impuestoPrincipal As Decimal
        Public Property ImpuestoPrincipal As Decimal
            Get
                Return _impuestoPrincipal
            End Get
            Private Set(value As Decimal)
                SetProperty(_impuestoPrincipal, value, NameOf(ImpuestoPrincipal))
            End Set
        End Property

        Private _totalLineaPrincipal As Decimal
        Public Property TotalLineaPrincipal As Decimal
            Get
                Return _totalLineaPrincipal
            End Get
            Private Set(value As Decimal)
                SetProperty(_totalLineaPrincipal, value, NameOf(TotalLineaPrincipal))
            End Set
        End Property

        Public ReadOnly Property MostrarPrecioOrigen As Boolean
            Get
                If PrecioEditadoManualmente OrElse String.IsNullOrWhiteSpace(CodigoMonedaOrigen) Then
                    Return False
                End If

                Dim actual As String = If(String.IsNullOrWhiteSpace(CodigoMonedaVisual), CodigoMonedaOrigen, CodigoMonedaVisual)
                Return Not String.Equals(CodigoMonedaOrigen.Trim(), actual.Trim(), StringComparison.OrdinalIgnoreCase)
            End Get
        End Property

        Public ReadOnly Property PrecioOrigenTexto As String
            Get
                If Not MostrarPrecioOrigen Then Return String.Empty
                Dim fmt As String = $"N{Math.Max(0, Math.Min(6, NumeroDecimalesOrigen))}"
                Return $"Orig: {SimboloMonedaOrigen} {PrecioUnitarioOrigen.ToString(fmt, CultureInfo.InvariantCulture)}"
            End Get
        End Property

        Public ReadOnly Property PrecioUnitarioFormateado As String
            Get
                Dim simbolo As String = If(String.IsNullOrWhiteSpace(SimboloVisual), SimboloPrincipal, SimboloVisual)
                Dim fmt As String = $"N{Math.Max(0, Math.Min(6, NumeroDecimalesVisual))}"
                Return $"{simbolo} {PrecioUnitarioVisual.ToString(fmt, CultureInfo.InvariantCulture)}"
            End Get
        End Property

        Public ReadOnly Property TotalLineaFormateado As String
            Get
                Dim simbolo As String = If(String.IsNullOrWhiteSpace(SimboloVisual), SimboloPrincipal, SimboloVisual)
                Dim fmt As String = $"N{Math.Max(0, Math.Min(6, NumeroDecimalesVisual))}"
                Return $"{simbolo} {TotalLineaVisual.ToString(fmt, CultureInfo.InvariantCulture)}"
            End Get
        End Property

        Public Sub ActualizarVistaMoneda(CodigoMoneda As String,
                                         Simbolo As String,
                                         Decimales As Integer,
                                         PrecioVisual As Decimal,
                                         TotalVisual As Decimal)
            CodigoMonedaVisual = If(CodigoMoneda, String.Empty).Trim()
            SimboloVisual = If(Simbolo, String.Empty).Trim()
            NumeroDecimalesVisual = Math.Max(0, Math.Min(6, Decimales))
            PrecioUnitarioVisual = Math.Round(PrecioVisual, NumeroDecimalesVisual, MidpointRounding.AwayFromZero)
            TotalLineaVisual = Math.Round(TotalVisual, NumeroDecimalesVisual, MidpointRounding.AwayFromZero)

            SincronizarTextoPrecio()
            OnPropertyChanged(NameOf(PrecioUnitarioFormateado))
            OnPropertyChanged(NameOf(TotalLineaFormateado))
            OnPropertyChanged(NameOf(MostrarPrecioOrigen))
            OnPropertyChanged(NameOf(PrecioOrigenTexto))
        End Sub

        Public Sub SincronizarTextoPrecio()
            Dim fmt As String = $"N{Math.Max(0, Math.Min(6, NumeroDecimalesVisual))}"
            PrecioEdicionTexto = PrecioUnitarioVisual.ToString(fmt, CultureInfo.InvariantCulture)
        End Sub

        Public Sub RecalcularLinea()
            Dim baseCalc As Decimal = Math.Round(Cantidad * PrecioUnitarioPrincipal, 2, MidpointRounding.AwayFromZero)
            Dim impCalc As Decimal = If(PorcentajeImpuesto > 0D,
                                        Math.Round(baseCalc * (PorcentajeImpuesto / 100D), 2, MidpointRounding.AwayFromZero),
                                        0D)
            SubtotalPrincipal = baseCalc
            ImpuestoPrincipal = impCalc
            TotalLineaPrincipal = baseCalc + impCalc
        End Sub
    End Class

    Public Class DatosDetalleGuardarVenta
        Public Property NumeroLinea As Integer
        Public Property CodigoProducto As String = String.Empty
        Public Property CodigoDepartamento As String = String.Empty
        Public Property DescripcionProducto As String = String.Empty
        Public Property Marca As String = String.Empty
        Public Property Presentacion As String = String.Empty
        Public Property Cantidad As Decimal
        Public Property CostoUnitarioPrincipal As Decimal
        Public Property PrecioUnitarioPrincipal As Decimal
        Public Property PorcentajeGananciaAplicado As Decimal?
        Public Property PorcentajeMinimoDepartamento As Decimal?
        Public Property PrecioEditadoManualmente As Boolean
        Public Property FormulaPoliticaAplicada As String = String.Empty
        Public Property PorcentajeImpuesto As Decimal
        Public Property SubtotalPrincipal As Decimal
        Public Property ImpuestoPrincipal As Decimal
        Public Property TotalLineaPrincipal As Decimal
    End Class

    Public Class DatosSnapshotTasaVenta
        Public Property CodigoMoneda As String = String.Empty
        Public Property FactorCambio As Decimal
        Public Property OperacionHaciaPrincipal As String = "M"
        Public Property TotalEquivalente As Decimal
    End Class

    Public Class DatosGuardarVenta
        Public Property IdAperturaCaja As Long
        Public Property CodigoVendedor As String = String.Empty
        Public Property NombreVendedor As String = String.Empty
        Public Property Localidad As String = String.Empty
        Public Property IdDispositivo As String = String.Empty
        Public Property CedulaCliente As String = String.Empty
        Public Property NombreCliente As String = String.Empty
        Public Property TelefonoCliente As String = String.Empty
        Public Property TipoCondicion As String = "CONTADO"
        Public Property CodigoMonedaPrincipal As String = String.Empty
        Public Property SubtotalPrincipal As Decimal
        Public Property ImpuestoPrincipal As Decimal
        Public Property TotalPrincipal As Decimal
        Public Property Observacion As String = String.Empty
        Public Property Detalles As List(Of DatosDetalleGuardarVenta) = New List(Of DatosDetalleGuardarVenta)
        Public Property TasasSnapshot As List(Of DatosSnapshotTasaVenta) = New List(Of DatosSnapshotTasaVenta)
    End Class

    Public Class ResultadoGuardarVenta
        Public Property IdVenta As Long
        Public Property CorrelativoNumero As Long
        Public Property NumeroVenta As String = String.Empty
        Public Property Estado As String = String.Empty
        Public Property TotalPrincipal As Decimal
        Public Property CodigoMonedaPrincipal As String = String.Empty
        Public Property FechaRegistro As DateTime
    End Class

End Namespace