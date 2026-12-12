


Imports CoreIGVMovil.AperturaCajaModels

Namespace Core


    Public Interface ISesionCaja
        ReadOnly Property TieneCajaActiva As Boolean
        ReadOnly Property IdAperturaActiva As Long?
        ReadOnly Property CajaActiva As CajaAbiertaDb
        Sub EstablecerCajaActiva(Caja As CajaAbiertaDb)
        Sub LimpiarCajaActiva()
    End Interface


End Namespace

