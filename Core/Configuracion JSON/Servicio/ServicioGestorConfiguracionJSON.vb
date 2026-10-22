Imports System.IO
Imports System.Text.Json
Imports System.Text.Json.Nodes

Public Class ServicioGestorConfiguracionJSON
    Implements IGestorConfiguracionJSON
    Private ReadOnly _rutaArchivo As String = "appsettings.json"
    Private ReadOnly _rutaRespaldo As String = "appsettings.backup,json"
    Public Sub GuardarDatos(Of T)(NombreSeccion As String, NuevoDato As T) Implements IGestorConfiguracionJSON.GuardarDatos

        'guardamos una copia de seguridad

        If File.Exists(_rutaArchivo) Then
            File.Copy(_rutaArchivo, _rutaRespaldo, overwrite:=True)

        End If
        Try

            Dim JsonString = File.ReadAllText(_rutaArchivo)
            Dim NodoRaiz = JsonNode.Parse(JsonString)

            Dim OpcionesSerializacion As New JsonSerializerOptions With {
            .WriteIndented = True
        }

            Dim NodoNuevo = JsonSerializer.SerializeToNode(NuevoDato, OpcionesSerializacion)

            NodoRaiz(NombreSeccion) = NodoNuevo

            File.WriteAllText(_rutaArchivo, NodoRaiz.ToJsonString(OpcionesSerializacion))

        Catch ex As Exception
            Throw New Exception($"Error al guardar la configuración en el JSON: {ex.Message}")
        End Try


    End Sub

    Public Sub GuardarMultiplesDatos(Cambios As Dictionary(Of String, Object)) Implements IGestorConfiguracionJSON.GuardarMultiplesDatos

        If File.Exists(_rutaRespaldo) Then
            File.Copy(_rutaRespaldo, _rutaArchivo, overwrite:=True)
        End If

        If File.Exists(_rutaArchivo) Then
            File.Copy(_rutaArchivo, _rutaRespaldo, overwrite:=True)
        End If

        Try

            Dim JSonTexto = File.ReadAllText(_rutaArchivo)
            Dim NodoRaiz = JsonNode.Parse(JSonTexto)

            Dim OpcionesSerializacion As New JsonSerializerOptions With {.WriteIndented = True}

            'Buscamos todos los cambios

            For Each Cambio In Cambios
                Dim NombreSeccion = Cambio.Key
                Dim NuevoCambio = Cambio.Value

                Dim NodoNuevo = JsonSerializer.SerializeToNode(NuevoCambio, OpcionesSerializacion)
                NodoRaiz(NombreSeccion) = NodoNuevo
            Next

            'Sobreescribimos

            File.WriteAllText(_rutaArchivo, NodoRaiz.ToJsonString(OpcionesSerializacion))

            'Si todo salio bien, limpiamos el respaldo

            If File.Exists(_rutaRespaldo) Then
                File.Delete(_rutaRespaldo)
            End If

        Catch ex As Exception
            ' Revertimos todo si hubo algún fallo
            If File.Exists(_rutaRespaldo) Then
                File.Copy(_rutaRespaldo, _rutaArchivo, overwrite:=True)
                File.Delete(_rutaRespaldo)
            End If
            Throw New Exception($"Fallo general al guardar las múltiples configuraciones. Se han descartado todos los cambios. Motivo: {ex.Message}")
        End Try





    End Sub
End Class
