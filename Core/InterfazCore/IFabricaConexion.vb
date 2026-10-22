Imports Microsoft.Data.SqlClient


Namespace Core
    Public Interface IFabricaConexion
        Function CrearConexion(Tipo As TipoBaseDatos) As SqlConnection
    End Interface
End Namespace

