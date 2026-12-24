namespace Gearberry;

// Retângulo no terreno, em metros. Construções de tamanhos diferentes usam a mesma conta de espaço.
public readonly record struct Area(float X0,float Z0,float X1,float Z1)
{
    public static Area Em(float x,float z,float meiaLargura,float meiaFundura) => new(x-meiaLargura,z-meiaFundura,x+meiaLargura,z+meiaFundura);
    public float Largura => X1-X0;
    public float Fundura => Z1-Z0;
    public bool Tem(float x,float z,float folga=0) => x>X0-folga && x<X1+folga && z>Z0-folga && z<Z1+folga;
    public bool Tem(Junta j,float folga=0) => Tem(j.X,j.Z,folga);
    public bool Cruza(Area o,float folga=0) => X0<o.X1+folga && X1>o.X0-folga && Z0<o.Z1+folga && Z1>o.Z0-folga;

    // Quartos de volta em torno de Y. A frente dos modelos aponta para −Z antes do giro.
    public static Junta Girar(int x,int z,int giro) => giro switch { 0=>new(x,z), 1=>new(z,-x), 2=>new(-x,-z), _=>new(-z,x) };
}
