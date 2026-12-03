# Sistema de Gestión de Gimnasio — Pro ZIZU

Aplicación web desarrollada con C#, ASP.NET Core MVC (.NET 9) y MySQL para la administración de un gimnasio.

## Funcionalidades

- Gestión de clientes, entrenadores y administradores.
- Gestión de productos, membresías y pagos.
- Tres niveles de acceso: Limitado, Medio y Completo.
- Inicio de sesión y cambio de contraseña.
- Historial de auditoría.
- Estadísticas con gráficas interactivas y filtros.
- Distribución de Poisson.
- Triggers para la actualización automática de estadísticas.

## Requisitos

- Visual Studio Code.
- SDK de .NET 9.
- MySQL (Aiven o XAMPP).
- DBCode.

## Instalación y ejecución

### 1. Descargar o clonar el repositorio

Abrir la carpeta del proyecto en Visual Studio Code.

### 2. Configurar la conexión a MySQL

Para conectarse a la base de datos en Aiven, ejecutar:

```powershell
dotnet user-secrets set "ConnectionStrings:Gimnasio" "Server=mysql-3efca537-jhonlimberpc-bdef.k.aivencloud.com;Port=11038;Database=gimnasio_db;User ID=avnadmin;Password=AVNS_zQNsYwxX9TZ_UVtXRlZ;SslMode=None;"
```

Reemplazar los valores con las credenciales proporcionadas por el responsable del proyecto.

Para utilizar MySQL local mediante XAMPP:

```powershell
dotnet user-secrets set "ConnectionStrings:Gimnasio" "Server=localhost;Port=3306;Database=gimnasio_db;User ID=root;Password=;SslMode=None;"
```

Si se utiliza una base de datos nueva, revisar y ejecutar el archivo `base.sql`.

### 3. Restaurar dependencias

```powershell
dotnet restore
```

### 4. Compilar el proyecto

```powershell
dotnet build
```

### 5. Ejecutar el proyecto

```powershell
dotnet run
```

Abrir en el navegador:

http://localhost:5211

Iniciar sesión con una cuenta de administrador autorizada.

## Proyecto integrador

- Programación II.
- Base de Datos I.
- Probabilidad y Estadística.

Carrera: Ingeniería de Sistemas.
