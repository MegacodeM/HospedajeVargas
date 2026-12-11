using Xunit;

// Cada prueba levanta contenedores y procesos reales; se evita competir por recursos de arranque.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
