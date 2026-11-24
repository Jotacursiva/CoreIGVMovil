# Módulo: Recepción Canasto (`RecepcionCanasto`)
**Fecha de inicio:** 20/11/2026  
**Proyectos involucrados:** `CoreIGVMovil` (Lógica/Datos) y `IGVMOVIL` (Vistas/UI)

---

## 1. Reglas de Arquitectura y Restricciones
* **Base de datos destino:** Instancia exclusiva configurada en `FabricaConexion` apuntando a la BD de **El Canasto**.
* **Permisos de BD (CRÍTICO):** La base de datos es **estrictamente de solo lectura**.
  * **Prohibido** usar `ComenzarProcesoTransaccion` o `SqlTransaction`.
  * **Obligatorio** ejecutar todas las operaciones mediante `ComenzarProcesoConsulta` pasando `Nothing` como transacción.
  * **Prohibido** ejecutar sentencias `INSERT`, `UPDATE`, `DELETE` o `CREATE` contra esta conexión.
* **Orden de desarrollo:** Flujo de adentro hacia afuera (`SQL` -> `Models` -> `Interfaz` -> `ConsultaSql` -> `Servicio` -> `Mensajeria` -> `ViewModels` -> `View`).
* **Los nombres de las funciones en ConsultaSql debe empezar por: `Consulta` y Seguido del nombre de lo que hace la consulta 
---

## 2. Matriz de Trazabilidad por Funcionalidad

| Caso de Uso | SQL / SP | Models | Interfaz | ConsultaSql | Servicio | Mensajeria | ViewModel | View (XAML) |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **1. Buscar producto por código de barra** | 🔄 En curso | ⬜ | ⬜ | ⬜ | ⬜ | ⬜ | ⬜ | ⬜ |


*(Leyenda: ⬜ Pendiente | 🔄 En progreso | ✅ Completado y probado)*

---

## 3. Estructura Base del Módulo
- [x] Creación de carpeta `ConsultaSql`
- [x] Creación de carpeta `Interfaz`
- [x] Creación de carpeta `Mensajeria`
- [x] Creación de carpeta `Models`
- [x] Creación de carpeta `ViewModels`
- [x] Configuración de nueva instancia en `FabricaConexion` (BD Canasto - Solo lectura)

---

## 4. Bitácora Diaria

### 20/11/2026
* **Completado:**
  * Se estructuraron las carpetas base del módulo en `CoreIGVMovil` (`ConsultaSql`, `Interfaz`, `Mensajeria`, `Models`, `ViewModels`).
  * Se configuró la nueva instancia en `FabricaConexion` apuntando exclusivamente a la base de datos de El Canasto.
* **Decisiones técnicas:**
  * Se definió el uso exclusivo de consultas sin transacción (`ComenzarProcesoConsulta`) debido a que el usuario/servidor de El Canasto opera en modo solo lectura.
  * Se priorizó construir y probar primero la capa de datos (`ConsultaSql`) antes de armar la interfaz gráfica.
* **En progreso / Siguiente paso inmediato:**
  1. Definir la consulta SQL (`SELECT` o SP) que busca el producto por código de barras (verificando tabla maestra de productos y tabla de códigos alternos/barras).
