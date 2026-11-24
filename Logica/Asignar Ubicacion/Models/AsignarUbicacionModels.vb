


Imports System.Globalization
Imports System.Text.RegularExpressions
Imports CoreIGVMovil.Core

Namespace AsignarUbicacionModels
    Public Enum ModoConteoInventario
        Sumar = 0
        ReemplazarValidar = 1
    End Enum
    Public Class DatosInsertarUbicacionProducto
        Public Property CodigoDeposito As String
        Public Property CodigoProducto As String
        Public Property Ubicacion As String
    End Class

    Public Class DatosBuscarDeposito
        Public Property CodigoDeposito As String
    End Class
    Public Class ResultadoBuscarDeposito
        Public Property DescripcionDeposito As String
        Public Property IdInventarioActivo As Integer
    End Class
    Public Class DatosBuscarCodigo
        Public Property CodigoProducto As String
        Public Property CodigoDeposito As String
        Public Property IdInventario As Integer
    End Class
    Public Class ResultadoBuscarCodigo
        Public Property Codigo As String
        Public Property Descripcion As String
        Public Property Marca As String
        Public Property Modelo As String
        Public Property CantidadTeorica As Decimal
        Public Property CantidadContada As Decimal
        Public Property UbicacionActual As String
    End Class

    Public Class DatosConsultarUbicacion
        Public Property CodigoDeposito As String
        Public Property CodigoProducto As String
    End Class
    Public Class ResultadoConsultarUbicacion
        Public Property Ubicacion As String
    End Class


    Public Class DatosInsertarConteoInventario
        Public Property IdInventario As Integer
        Public Property CodigoProducto As String
        Public Property CodigoDeposito As String
        Public Property Ubicacion As String
        Public Property CantidadContada As Decimal
        Public Property CantidadTeoricaMomento As Decimal
        Public Property ReemplazarConteoAnterior As Boolean
    End Class

    Public Class DatosGuardarUbicacionInventario
        Public Property IdInventario As Integer
        Public Property CodigoDeposito As String
        Public Property DatosUbicacion As IEnumerable(Of DatosInsertarUbicacionProducto)
        Public Property DatosConteo As IEnumerable(Of DatosInsertarConteoInventario)
    End Class






    Public Class ListaProducto
        Inherits VMBASE

        Public Property Codigo As String
        Public Property Producto As String
        Public Property Marca As String
        Public Property Modelo As String

        Private _cantidadTeorica As Decimal
        Public Property YaTieneEstaUbicacion As Boolean = False
        ''' <summary>
        ''' La cantidad que está en sistema (MA_DEPOPROD - PRE_REGISTROVENTAS)
        ''' </summary>
        Public Property CantidadTeorica As Decimal
            Get
                Return _cantidadTeorica
            End Get
            Set(value As Decimal)
                If _cantidadTeorica <> value Then
                    SetProperty(_cantidadTeorica, value, NameOf(CantidadTeorica))
                    NotificarCalculosInventario()
                End If
            End Set
        End Property

        Private _cantidadContada As Decimal
        ''' <summary>
        ''' La cantidad que ya fue guardada previamente en SQL para este IdInventario
        ''' </summary>
        Public Property CantidadContada As Decimal
            Get
                Return _cantidadContada
            End Get
            Set(value As Decimal)
                If _cantidadContada <> value Then
                    SetProperty(_cantidadContada, value, NameOf(CantidadContada))
                    NotificarCalculosInventario()
                End If
            End Set
        End Property

        Private _cantidadAcumuladaSesion As Decimal = 0D
        ''' <summary>
        ''' Guarda temporalmente lo que ya habías contado en ESTE estante cuando eliges SUMAR
        ''' para que puedas digitar solo las unidades adicionales sin hacer sumas mentales.
        ''' </summary>
        Public Property CantidadAcumuladaSesion As Decimal
            Get
                Return _cantidadAcumuladaSesion
            End Get
            Set(value As Decimal)
                If _cantidadAcumuladaSesion <> value Then
                    SetProperty(_cantidadAcumuladaSesion, value, NameOf(CantidadAcumuladaSesion))
                    NotificarCalculosInventario()
                End If
            End Set
        End Property

        Private _esModoSumaPanel As Boolean = False
        Public Property EsModoSumaPanel As Boolean
            Get
                Return _esModoSumaPanel
            End Get
            Set(value As Boolean)
                If _esModoSumaPanel <> value Then
                    SetProperty(_esModoSumaPanel, value, NameOf(EsModoSumaPanel))
                    NotificarCalculosInventario()
                End If
            End Set
        End Property

        Private _modoGuardadoSql As ModoConteoInventario = ModoConteoInventario.Sumar
        ''' <summary>
        ''' Indica si al guardar en SQL se suma a los conteos previos o si se anulan los anteriores para validar.
        ''' </summary>
        Public Property ModoGuardadoSql As ModoConteoInventario
            Get
                Return _modoGuardadoSql
            End Get
            Set(value As ModoConteoInventario)
                If _modoGuardadoSql <> value Then
                    SetProperty(_modoGuardadoSql, value, NameOf(ModoGuardadoSql))
                    NotificarCalculosInventario()
                End If
            End Set
        End Property

        Private _cantidadReal As String = String.Empty
        ''' <summary>
        ''' Texto digitado actualmente en el Entry del Panel de Conteo
        ''' </summary>
        Public Property CantidadReal As String
            Get
                Return _cantidadReal
            End Get
            Set(value As String)
                If _cantidadReal <> value Then
                    SetProperty(_cantidadReal, value, NameOf(CantidadReal))
                    NotificarCalculosInventario()
                End If
            End Set
        End Property

        Public ReadOnly Property CantidadRealNumerica As Decimal
            Get
                If String.IsNullOrWhiteSpace(CantidadReal) Then Return 0D
                Dim valor As Decimal = 0D
                Dim normalizado As String = CantidadReal.Trim().Replace(","c, "."c)
                Decimal.TryParse(normalizado, NumberStyles.Number, CultureInfo.InvariantCulture, valor)
                Return valor
            End Get
        End Property

        ''' <summary>
        ''' Total real contado en ESTA ubicación (incluye lo que estés sumando en vivo en el panel)
        ''' </summary>
        Public ReadOnly Property CantidadTotalEstaPasada As Decimal
            Get
                Return CantidadAcumuladaSesion + CantidadRealNumerica
            End Get
        End Property

        ''' <summary>
        ''' Conteo previo de SQL que participa en la suma (si el usuario eligió validar/reemplazar, se toma como 0)
        ''' </summary>
        Public ReadOnly Property CantidadContadaEfectivaSql As Decimal
            Get
                If ModoGuardadoSql = ModoConteoInventario.ReemplazarValidar Then Return 0D
                Return CantidadContada
            End Get
        End Property

        Public ReadOnly Property TotalContado As Decimal
            Get
                Return CantidadContadaEfectivaSql + CantidadTotalEstaPasada
            End Get
        End Property

        Public ReadOnly Property Diferencia As Decimal
            Get
                Return TotalContado - CantidadTeorica
            End Get
        End Property

        Public ReadOnly Property EstadoDiferencia As Integer
            Get
                If Diferencia < 0D Then Return -1
                If Diferencia > 0D Then Return 1
                Return 0
            End Get
        End Property

        Public ReadOnly Property TextoEstadoInventario As String
            Get
                If Diferencia < 0D Then Return "Falta"
                If Diferencia > 0D Then Return "Sobra"
                Return "Cuadra"
            End Get
        End Property

        Public ReadOnly Property TieneTeoricoNegativo As Boolean
            Get
                Return CantidadTeorica < 0D
            End Get
        End Property

        Public ReadOnly Property PuedeIgualarTeorico As Boolean
            Get
                Return CantidadTeorica > 0D AndAlso CantidadTeorica > (CantidadContadaEfectivaSql + CantidadAcumuladaSesion)
            End Get
        End Property

        ''' <summary>
        ''' Mensaje informativo que aparece en el Panel de Conteo cuando estás sumando o validando un reconteo
        ''' </summary>
        Public ReadOnly Property TextoModoConteo As String
            Get
                If EsModoSumaPanel AndAlso CantidadAcumuladaSesion > 0D Then
                    Return $"➕ Sumando sobre las {CantidadAcumuladaSesion:0.##} ya contadas en este estante (Total estante: {CantidadTotalEstaPasada:0.##})"
                End If

                If ModoGuardadoSql = ModoConteoInventario.ReemplazarValidar AndAlso CantidadContada > 0D Then
                    Return $"🔄 Modo validación: reemplazará las {CantidadContada:0.##} contadas anteriormente"
                End If

                If CantidadContada > 0D Then
                    Return $"➕ Se sumará a las {CantidadContada:0.##} ya registradas en el inventario"
                End If

                Return String.Empty
            End Get
        End Property

        Public ReadOnly Property MostrarAvisoModoConteo As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(TextoModoConteo)
            End Get
        End Property

        ' =========================================================================
        ' MÉTODOS DE OPERACIÓN DEL PANEL DE CONTEO
        ' =========================================================================

        ''' <summary>
        ''' Prepara el panel para SUMAR nuevas unidades encima de lo ya digitado en este estante.
        ''' </summary>
        Public Sub PrepararParaSumarEnEstante()
            CantidadAcumuladaSesion = CantidadTotalEstaPasada
            CantidadReal = String.Empty
            EsModoSumaPanel = True
            NotificarCalculosInventario()
        End Sub

        ''' <summary>
        ''' Prepara el panel para REEMPLAZAR (volver a tipiar desde cero) lo contado en este estante.
        ''' </summary>
        Public Sub PrepararParaReemplazarEnEstante()
            Dim valorActual As Decimal = CantidadTotalEstaPasada
            CantidadAcumuladaSesion = 0D
            EsModoSumaPanel = False
            ' Mantiene el valor actual visible (el Entry lo selecciona todo al abrir para sobrescribirlo al primer toque)
            CantidadReal = If(valorActual = 0D, String.Empty, valorActual.ToString("0.##", CultureInfo.InvariantCulture))
            NotificarCalculosInventario()
        End Sub

        ''' <summary>
        ''' Al cerrar/confirmar el panel, consolida cualquier suma parcial dentro de CantidadReal.
        ''' </summary>
        Public Sub ConsolidarEdicionPanel()
            If EsModoSumaPanel Then
                Dim totalConsolidado As Decimal = CantidadTotalEstaPasada
                CantidadAcumuladaSesion = 0D
                EsModoSumaPanel = False
                CantidadReal = If(totalConsolidado = 0D, String.Empty, totalConsolidado.ToString("0.##", CultureInfo.InvariantCulture))
            End If
            ConfirmarYLimpiarRespaldo()
        End Sub

        Public Sub IncrementarUnidad()
            Dim nuevoValor As Decimal = CantidadRealNumerica + 1D
            CantidadReal = nuevoValor.ToString("0.##", CultureInfo.InvariantCulture)
        End Sub

        Public Sub DecrementarUnidad()
            Dim actual As Decimal = CantidadRealNumerica
            If actual <= 0D Then Return
            Dim nuevoValor As Decimal = Math.Max(0D, actual - 1D)
            CantidadReal = If(nuevoValor = 0D, String.Empty, nuevoValor.ToString("0.##", CultureInfo.InvariantCulture))
        End Sub

        Public Sub SumarCantidad(monto As Decimal)
            Dim nuevoValor As Decimal = Math.Max(0D, CantidadRealNumerica + monto)
            CantidadReal = If(nuevoValor = 0D, String.Empty, nuevoValor.ToString("0.##", CultureInfo.InvariantCulture))
        End Sub

        Public Sub IgualarConTeorico()
            If Not PuedeIgualarTeorico Then Return
            Dim faltante As Decimal = CantidadTeorica - (CantidadContadaEfectivaSql + CantidadAcumuladaSesion)
            CantidadReal = faltante.ToString("0.##", CultureInfo.InvariantCulture)
        End Sub

        Private Sub NotificarCalculosInventario()
            OnPropertyChanged(NameOf(CantidadRealNumerica))
            OnPropertyChanged(NameOf(CantidadTotalEstaPasada))
            OnPropertyChanged(NameOf(CantidadContadaEfectivaSql))
            OnPropertyChanged(NameOf(TotalContado))
            OnPropertyChanged(NameOf(Diferencia))
            OnPropertyChanged(NameOf(EstadoDiferencia))
            OnPropertyChanged(NameOf(TextoEstadoInventario))
            OnPropertyChanged(NameOf(TieneTeoricoNegativo))
            OnPropertyChanged(NameOf(PuedeIgualarTeorico))
            OnPropertyChanged(NameOf(TextoModoConteo))
            OnPropertyChanged(NameOf(MostrarAvisoModoConteo))
        End Sub


        ' =========================================================================
        ' RESPALDO TEMPORAL (SNAPSHOT) PARA PERMITIR CANCELAR SIN PERDER DATOS
        ' =========================================================================
        Private _respaldoCantidadReal As String = String.Empty
        Private _respaldoAcumuladaSesion As Decimal = 0D
        Private _respaldoEsModoSumaPanel As Boolean = False
        Private _respaldoModoGuardadoSql As ModoConteoInventario = ModoConteoInventario.Sumar
        Private _tieneRespaldo As Boolean = False

        ''' <summary>
        ''' Toma una fotografía del estado actual antes de abrir el Panel de Conteo.
        ''' </summary>
        Public Sub GuardarRespaldoEdicion()
            _respaldoCantidadReal = CantidadReal
            _respaldoAcumuladaSesion = CantidadAcumuladaSesion
            _respaldoEsModoSumaPanel = EsModoSumaPanel
            _respaldoModoGuardadoSql = ModoGuardadoSql
            _tieneRespaldo = True
        End Sub

        ''' <summary>
        ''' Revierte cualquier cambio hecho dentro del Panel de Conteo si el usuario pulsa Cancelar (X) o Atrás.
        ''' </summary>
        Public Sub RestaurarRespaldoEdicion()
            If Not _tieneRespaldo Then Return

            CantidadAcumuladaSesion = _respaldoAcumuladaSesion
            EsModoSumaPanel = _respaldoEsModoSumaPanel
            ModoGuardadoSql = _respaldoModoGuardadoSql
            CantidadReal = _respaldoCantidadReal
            _tieneRespaldo = False
            NotificarCalculosInventario()
        End Sub

        ''' <summary>
        ''' Limpia el respaldo una vez que el usuario confirmó sus cambios.
        ''' </summary>
        Public Sub ConfirmarYLimpiarRespaldo()
            _tieneRespaldo = False
        End Sub

    End Class

    Public Enum Enfocar
        TbDeposito
        TbUbicacion
        TbCodigo
        ConteoProducto
    End Enum






End Namespace
