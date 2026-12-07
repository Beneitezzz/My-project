# Proyecto: Ferretería Post-Apocalíptica (Tycoon)

## Concepto Central

Un juego de gestión y simulación en primera persona ambientado en un mundo post-apocalíptico. El jugador es dueño de una ferretería que funciona como punto de intercambio y supervivencia dentro de un mundo destruido. La propuesta combina mecánicas de **tycoon** (administración del negocio, expansión, economía) con **exploración en primera persona** e **interacción con NPCs** que tienen sus propias historias y necesidades.

La ferretería no es solo un negocio: es uno de los pocos lugares donde los sobrevivientes pueden conseguir las herramientas que necesitan para reconstruir el mundo.

---

## Pilares del Juego

| Pilar | Descripción |
|---|---|
| **Gestión** | Administrar stock, precios, personal y el flujo de caja |
| **Expansión** | Ampliar el local, abrir nuevas secciones, desbloquear zonas |
| **Exploración** | Salir al mundo a buscar materiales y mercadería |
| **Narrativa** | NPCs con historias, facciones y eventos que dan contexto al mundo |

---

## Loop de Juego Principal

```
Explorar ruinas → Conseguir materiales/mercadería
        ↓
Procesar y reponer el stock en estanterías
        ↓
Abrir la tienda → Atender clientes → Ganar dinero
        ↓
Reinvertir en mejoras, expansiones y equipamiento
        ↓
        (repetir con mayor escala y complejidad)
```

---

## Estado Actual (Implementado)

- **Movimiento en primera persona** con sistema de input moderno (Unity Input System)
- **Interacción con objetos**: recoger cajas de mercadería, reponer estanterías
- **Estanterías** con capacidad máxima, indicador de reposición y venta por ítem
- **IA de clientes**: entran cuando la tienda está abierta, eligen estantería, pagan y se retiran
- **Generador de clientes** configurable (delay, frecuencia)
- **Economía básica**: dinero en caja, suma por ventas
- **Cartel de apertura/cierre**: alterna el estado de la tienda y afecta el comportamiento de los NPCs
- **Sistema de construcción**: modo fantasma para colocar muebles con rotación y confirmación
- **Computadora in-game**: menú para comprar mejoras y mobiliario con el dinero ganado
- **ScriptableObjects** para ítems (`ItemData`) y mejoras (`MejoraData`): datos desacoplados del código

---

## Features Recomendadas / Visión a Futuro

### Economía y Gestión
- **Sistema de precios dinámico**: el jugador define el precio de cada producto; la demanda varía según escasez y eventos del mundo
- **Regateo con clientes**: los NPCs ofrecen contra-propuestas según su personalidad y necesidad
- **Contabilidad básica**: ver ingresos, egresos y márgenes por categoría de producto
- **Personal contratado**: contratar sobrevivientes como cajeros, repositores o guardias de seguridad
- **Órdenes de encargo**: NPCs hacen pedidos específicos con fecha límite y mayor recompensa

### Exploración
- **Salidas al exterior**: el jugador puede salir a zonas del mapa (fábricas abandonadas, pueblos destruidos) a recolectar materiales
- **Inventario de exploración**: mochila con espacio limitado que obliga a priorizar qué traer
- **Peligros del mundo exterior**: zonas contaminadas, criaturas o saqueadores que dificultan la recolección
- **Salvamento y reparación**: encontrar ítems rotos que se pueden reparar antes de venderlos, aumentando su valor

### Expansión del Negocio
- **Nuevas secciones**: ampliar el local con secciones especializadas (herramientas eléctricas, materiales de construcción, semillas/agricultura)
- **Segundo local**: abrir sucursales en otras zonas del mapa, con sus propios desafíos logísticos
- **Almacén trasero**: área de depósito para guardar stock sin exponer en góndola
- **Decoración funcional**: elementos decorativos que mejoran la experiencia del cliente y suben el flujo de visitas

### NPCs y Facciones
- **Facciones del mundo**: distintos grupos de sobrevivientes (militares, comunidad civil, saqueadores reformados) con preferencias y reputación propias
- **Relaciones con NPCs**: construir relaciones que desbloquean descuentos en proveedores, misiones secundarias o protección
- **Clientes recurrentes**: NPCs que vuelven, recuerdan lo que compraron y evolucionan según el progreso del mundo
- **Sistema de reputación**: ser conocido como honesto, caro, o especialista en cierto rubro afecta qué clientes llegan

### Eventos y Mundo Vivo
- **Eventos aleatorios**: ataques de saqueadores, visitas de caravanas comerciales, desastres naturales
- **Ciclo de día/noche**: de noche la tienda cierra, los peligros aumentan y es momento de gestionar el inventario
- **Economía del mundo**: si vendés muchos clavos a constructores, el pueblo crece visualmente; si vendés armas, aumenta la violencia
- **Historia principal**: una narrativa que avanza según los NPCs con quienes interactuás y las decisiones que tomás

### Producción y Artesanía
- **Taller propio**: fabricar ítems básicos a partir de materiales recolectados (tornillos, bisagras, cadenas)
- **Cadena de suministro**: negociar con proveedores del mundo exterior para recibir entregas periódicas
- **Especialización**: decidir qué tipo de ferretería ser (construcción, electrónica, supervivencia) y desbloquear ramas distintas

---

## Referentes del Género

| Juego | Qué tomar |
|---|---|
| **Moonlighter** | Loop exploración ↔ tienda; pricing dinámico; progresión de mapa |
| **Recettear** | Gestión de inventario como mecánica central; regateo con NPCs |
| **My Time at Portia** | Mundo post-apocalíptico amigable; relaciones con NPCs; encargos |
| **Shop Titans** | Especialización de tienda por categorías; sistema de empleados |
| **Stardew Valley** | Ritmo día/noche; relaciones con NPCs que evolucionan |
| **Rimworld** | Eventos imprevisibles; economía dinámica; storytelling emergente |

---

## Motor y Tecnología

- **Engine**: Unity 6
- **Perspectiva**: Primera persona (3D)
- **Navegación de NPCs**: Unity NavMesh
- **Input**: Unity Input System (nuevo)
- **Datos**: ScriptableObjects para ítems y mejoras (fácilmente extensible)
