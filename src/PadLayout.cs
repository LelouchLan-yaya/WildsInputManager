// Dimensions in the 520 x 410 illustration. Both the procedural artwork and
// the interactive overlay use these centers. Rear controls have their own rail.
internal sealed class PadLayout {
    public readonly int crossX,crossY,crossPitch,buttonsX,buttonsY,buttonPitch,radius;
    public readonly int leftX,leftY,rightX,rightY,shareX,shareY;
    public const int Outer=81,Inner=147,ShoulderY=24;
    static readonly int[,] centers={
        // D-pad       face buttons     left      right     aux
        {112,151,26, 408,151,30,16, 184,222, 336,222, 151,110}, // DualSense
        {196,222,28, 381,147,33,16, 138,147, 322,220, 211,146}, // Xbox Series
        {189,222,29, 383,155,38,18, 124,155, 322,222, 201,123}, // Switch Pro
        {119,163,26, 401,163,33,16, 186,228, 334,228, 168,103}, // DualShock 4
        {192,222,29, 393,141,36,16, 126,139, 326,221, 205,141}  // 360
    };
    public PadLayout(int i){
        crossX=centers[i,0];crossY=centers[i,1];crossPitch=centers[i,2];
        buttonsX=centers[i,3];buttonsY=centers[i,4];buttonPitch=centers[i,5];radius=centers[i,6];
        leftX=centers[i,7];leftY=centers[i,8];rightX=centers[i,9];rightY=centers[i,10];
        shareX=centers[i,11];shareY=centers[i,12];
    }
}
