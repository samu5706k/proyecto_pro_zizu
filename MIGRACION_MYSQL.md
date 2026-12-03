#  Sistema de Gestión de Gimnasio — Pro ZIZU

Sistema web desarrollado para facilitar la administración de un gimnasio, integrando la gestión de clientes, personal, membresías, pagos, inventario y análisis estadístico.

Proyecto integrador de las asignaturas de Programación II, Base de Datos I y Probabilidad y Estadística.

##  Tecnologías utilizadas

- C#
- ASP.NET Core MVC (.NET 9)
- MySQL / MariaDB
- MySqlConnector
- Bootstrap
- Bootstrap Icons
- Chart.js
- HTML, CSS y JavaScript
- Visual Studio Code
- DBCode
- Aiven
- Git y GitHub

##  Funcionalidades del sistema

| Módulo | Descripción |
|---|---|
| Clientes | Registro, búsqueda, modificación y eliminación de socios. |
| Entrenadores | Administración del personal y sus especialidades. |
| Administradores | Gestión de cuentas, permisos y niveles de acceso. |
| Productos | Control de productos, precios, categorías y stock. |
| Membresías | Gestión de planes, vigencia y vencimientos. |
| Pagos | Registro de ingresos, métodos de pago y saldos pendientes. |
| Estadísticas | Panel interactivo con indicadores, gráficas y filtros. |
| Auditoría | Historial de actividades realizadas por los administradores. |
| Seguridad | Autenticación, cambio de contraseña y control de sesiones. |

##  Niveles de acceso

El sistema cuenta con tres niveles de administración.

| Permisos | Limitado | Medio | Completo |
|---|:---:|:---:|:---:|
| Registrar y eliminar clientes | ✅ | ✅ | ✅ |
| Modificar clientes | ❌ | ✅ | ✅ |
| Consultar entrenadores | ✅ | ✅ | ✅ |
| Registrar y editar entrenadores | ❌ | ✅ | ✅ |
| Eliminar entrenadores | ❌ | ❌ | ✅ |
| Gestionar membresías | ✅ | ✅ | ✅ |
| Registrar pagos | ✅ | ✅ | ✅ |
| Modificar pagos | ❌ | ✅ | ✅ |
| Eliminar pagos | ❌ | ❌ | ✅ |
| Registrar y editar productos | ❌ | ✅ | ✅ |
| Eliminar productos | ❌ | ❌ | ✅ |
| Consultar estadísticas generales | ✅ | ✅ | ✅ |
| Consultar estadísticas económicas detalladas | ❌ | ✅ | ✅ |
| Gestionar administradores | ❌ | ❌ | ✅ |
| Consultar auditoría | ❌ | ❌ | ✅ |
| Cambiar su propia contraseña | ✅ | ✅ | ✅ |

Las eliminaciones están sujetas a las restricciones de integridad de la base de datos.

##  Estadísticas

El sistema cuenta con un panel estadístico interactivo que permite visualizar:

- Crecimiento mensual de clientes.
- Distribución de edades.
- Clientes activos e inactivos.
- Ingresos diarios y mensuales.
- Comparaciones entre periodos.
- Métodos de pago.
- Membresías vigentes, vencidas y próximas a vencer.
- Especialidades de entrenadores.
- Estado del inventario.
- Distribución de Poisson.
- Estadísticas administrativas y de auditoría.

Las gráficas se generan mediante Chart.js utilizando los datos obtenidos de MySQL.

Los filtros permiten consultar diferentes periodos de tiempo. La distribución de Poisson permite estimar la probabilidad de nuevas inscripciones a partir del promedio histórico diario.

##  Triggers de MySQL

El sistema utiliza cuatro triggers para mantener automáticamente la información estadística.

| Trigger | Evento | Función |
|---|---|---|
| tr_pago_insertar | AFTER INSERT | Actualiza los ingresos al registrar un pago. |
| tr_pago_actualizar | AFTER UPDATE | Actualiza los montos y fechas de los pagos modificados. |
| tr_pago_eliminar | AFTER DELETE | Descuenta los pagos eliminados. |
| tr_cliente_insertar | AFTER INSERT | Registra las nuevas inscripciones de clientes. |

Estos triggers permiten mantener actualizadas las tablas estadísticas sin necesidad de ejecutarlos manualmente desde C#.

##  Base de datos

Nombre de la base de datos:

`gimnasio_db`

### Tablas

| Tabla | Descripción |
|---|---|
| administradores | Información de administradores. |
| credenciales_admin | Hashes de contraseñas y control de sesiones. |
| clientes | Información de socios. |
| entrenadores | Información del personal. |
| productos | Inventario del gimnasio. |
| membresias | Planes asignados a clientes. |
| pagos | Registros de pagos. |
| auditoria | Historial de actividades del sistema. |
| estadisticas_clientes | Historial de inscripciones. |
| estadisticas_pagos | Resumen diario de ingresos y cantidad de pagos. |

### Relaciones principales

- Administradores — Credenciales: uno a cero o uno.
- Clientes — Membresías: uno a muchos.
- Membresías — Pagos: uno a muchos.

Las tablas estadísticas se mantienen mediante triggers. La auditoría conserva el historial de actividades aunque se elimine una cuenta de administrador.

##  Requisitos

Para ejecutar el proyecto se necesita:

- SDK de .NET 9.
- Visual Studio Code.
- Git.
- MySQL local mediante XAMPP o una conexión MySQL en Aiven.
- DBCode u otro cliente compatible con MySQL.
- Conexión a Internet para cargar Chart.js y Bootstrap Icons desde CDN.

##  Instalación y ejecución

### 1. Clonar el repositorio

```powershell
git clone https://github.com/samu5706k/proyecto_pro_zizu.git
cd proyecto_pro_zizu
code .
```

### 2. Configurar la base de datos

Para una instalación nueva, revisar y ejecutar el archivo `base.sql` desde DBCode.

Si se utiliza XAMPP, iniciar únicamente el servicio MySQL. No es necesario iniciar Apache.

Si se utiliza Aiven, conectarse al servidor MySQL proporcionado.

Si la base de datos ya existe, aplicar solamente las actualizaciones SQL pendientes, sin volver a ejecutar todo el archivo.

### 3. Configurar la conexión

Abrir la terminal dentro de la carpeta que contiene `gimnasio.csproj`.

#### Conexión local con XAMPP

```powershell
dotnet user-secrets set "ConnectionStrings:Gimnasio" "Server=127.0.0.1;Port=3306;Database=gimnasio_db;User ID=root;Password=;SslMode=None;"
```

#### Conexión en la nube con Aiven

```powershell
dotnet user-secrets set "ConnectionStrings:Gimnasio" "Server=mysql-3efca537-jhonlimberpc-bdef.k.aivencloud.com;Port=11038;Database=gimnasio_db;User ID=avnadmin;Password=AVNS_zQNsYwxX9TZ_UVtXRlZ;SslMode=None;"
```

Reemplazar los valores según las credenciales del servidor.

El proyecto ya cuenta con UserSecretsId, por lo que no es necesario inicializar nuevamente User Secrets.

### 4. Restaurar dependencias

```powershell
dotnet restore
```

### 5. Compilar el proyecto

```powershell
dotnet build
```

### 6. Ejecutar la aplicación

```powershell
dotnet run 
```

Abrir en el navegador:

http://localhost:5211

Mantener la terminal abierta mientras se utiliza el sistema.

##  Inicio de sesión y seguridad

Para ingresar al sistema se necesita una cuenta de administrador activa con sus credenciales registradas.

En una instalación nueva, el responsable del sistema debe preparar una cuenta inicial de acceso completo y generar su hash mediante PasswordHasher de ASP.NET Core.

El sistema incluye:

- Autenticación mediante cookies.
- Contraseñas protegidas mediante hashes.
- Mostrar y ocultar contraseña.
- Cambio de contraseña.
- Control de acceso por niveles.
- Validación de sesiones.
- Invalidación de sesiones al cambiar la contraseña.
- Protección de rutas privadas.
- Protección contra eliminación o desactivación de la propia cuenta.
- Validación de CI y correos duplicados en clientes.

No publicar contraseñas, credenciales de conexión ni hashes de cuentas en GitHub.

##  Auditoría

La ventana de auditoría está disponible exclusivamente para administradores con acceso completo.

Permite consultar:

- Administrador responsable.
- Nivel de acceso.
- Módulo afectado.
- Tipo de operación.
- Identificador del registro, cuando está disponible.
- Fecha y hora de la actividad.

Se registran operaciones de creación, modificación, eliminación, cambios de estado y cambios de contraseña realizados mediante la aplicación.

Las actividades realizadas directamente desde MySQL no se registran en esta ventana.

##  Estructura del proyecto

```text
proyecto_pro_zizu/
├── Controllers/
├── Models/
├── Services/
├── Views/
├── wwwroot/
├── Properties/
├── base.sql
├── Program.cs
├── gimnasio.csproj
├── appsettings.json
├── .gitignore
└── README.md
```

##  Integración académica

### Programación II

Desarrollo de una aplicación web mediante C#, ASP.NET Core MVC, programación orientada a objetos, repositorios, validaciones y control de acceso.

### Base de Datos I

Diseño de tablas, relaciones, restricciones de integridad, consultas SQL, triggers y almacenamiento de información en MySQL.

### Probabilidad y Estadística

Análisis de datos mediante gráficas, porcentajes, frecuencias, tendencias, comparaciones y distribución de Poisson.

##  Proyecto académico

Sistema de Gestión de Gimnasio — Pro ZIZU

Carrera: Ingeniería de Sistemas

Desarrollado con fines académicos y demostrativos.
