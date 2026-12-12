
Imports System.Threading
Imports CoreIGVMovil.AperturaCajaModels

Namespace Core
    Public Class SesionCaja
        Implements ISesionCaja

        Private _cajaActiva As CajaAbiertaDb = Nothing

        Public ReadOnly Property TieneCajaActiva As Boolean Implements ISesionCaja.TieneCajaActiva
            Get
                Return _cajaActiva IsNot Nothing AndAlso _cajaActiva.IdApertura > 0
            End Get
        End Property

        Public ReadOnly Property IdAperturaActiva As Long? Implements ISesionCaja.IdAperturaActiva
            Get
                If Not TieneCajaActiva Then Return Nothing
                Return _cajaActiva.IdApertura
            End Get
        End Property

        Public ReadOnly Property CajaActiva As CajaAbiertaDb Implements ISesionCaja.CajaActiva
            Get
                Return _cajaActiva
            End Get
        End Property

        Public Sub EstablecerCajaActiva(Caja As CajaAbiertaDb) Implements ISesionCaja.EstablecerCajaActiva
            _cajaActiva = Caja
        End Sub

        Public Sub LimpiarCajaActiva() Implements ISesionCaja.LimpiarCajaActiva
            _cajaActiva = Nothing
        End Sub

    End Class


End Namespace


