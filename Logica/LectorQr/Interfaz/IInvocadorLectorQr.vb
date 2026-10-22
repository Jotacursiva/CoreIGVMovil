Namespace Logica
    Public Interface IInvocadorLectorQr
        Function MostrarVentanaEscaner(Optional ReglaPrefijo As Func(Of String, Boolean) = Nothing) As Task(Of String)
    End Interface

End Namespace
