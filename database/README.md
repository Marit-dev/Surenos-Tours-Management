# Base de datos

Carpeta reservada para documentación y scripts revisados de SQL Server. Base propuesta: SQL Server 2022 (16.x), edición Developer para desarrollo o instancia compatible existente.

Esta inicialización no crea bases, tablas, usuarios, datos ni migraciones. SurenosToursDbContext no contiene entidades. Tampoco se ejecuta EnsureCreated, Migrate ni conexiones durante el arranque o health check.

Configurar ConnectionStrings:DefaultConnection mediante secretos de usuario o la variable ConnectionStrings__DefaultConnection cuando se utilice persistencia. TrustServerCertificate=True en el ejemplo es solo para desarrollo local. No guardar respaldos, archivos de datos ni credenciales en Git.

