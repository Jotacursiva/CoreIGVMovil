Public Interface IGestorConfiguracionJSON

    Sub GuardarDatos(Of T)(Dato As String, NuevoDato As T)

    Sub GuardarMultiplesDatos(Cambios As Dictionary(Of String, Object))

End Interface
