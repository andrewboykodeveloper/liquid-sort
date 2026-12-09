using LiquidSort.Core;

namespace LiquidSort.Unity
{
    internal static class ShopScenes
    {
        internal enum Guest
        {
            None,
            Tobias,
            Greta,
        }

        private const float BackScale = 1.03f;
        private const float BackParallax = 0.95f;
        private const float GroundX = 376f;
        private const float GroundY = 1392f;

        private const float HeroX = 560f;
        private const float HeroY = 1262f;
        private const float HeroScale = 0.58f;
        private const float GuestX = 62f;
        private const float GuestY = 1352f;
        private const float GuestScale = 0.66f;
        private const float DoorX = 62f;
        private const float DoorY = 952f;
        private const float DoorScale = 0.37f;
        private const float GretaX = 168f;
        private const float GretaScale = 0.64f;
        private const float GretaDoorX = 70f;
        private const float GretaDoorScale = 0.33f;
        private const float CatX = 420f;
        private const float CatY = 942f;
        private const float CatScale = 0.35f;
        private const float CatHandoverX = 458f;

        private const float StreetHeroX = 560f;
        private const float StreetHeroY = 1300f;
        private const float StreetHeroScale = 0.36f;
        private const float GreetX = 500f;
        private const float GreetY = 1290f;
        private const float GreetScale = 0.40f;
        private const float WetCatX = 300f;
        private const float WetCatY = 1068f;
        private const float WetCatScale = 0.27f;
        private const float InsideX = 178f;
        private const float InsideFromX = 120f;
        private const float InsideY = 1330f;
        private const float InsideScale = 0.62f;

        private const float FlaskHandX = 358f;
        private const float FlaskHandY = 765f;
        private const float FlaskTakenX = 292f;
        private const float FlaskTakenY = 887f;
        private const float FlaskScale = 0.16f;
        private const float CounterFlaskX = 352f;
        private const float CounterFlaskY = 944f;

        private static ShopFigure Plate => new ShopFigure(ArtKeys.ShopPlate, 752f, 1392f, 376f, 1392f);
        private static ShopFigure Street => new ShopFigure(ArtKeys.ShopOutside, 752f, 1392f, 376f, 1392f);
        private static ShopFigure Counter => new ShopFigure(ArtKeys.ShopCounter, 690f, 591f, 314f, 622f);
        private static ShopFigure Door => new ShopFigure(ArtKeys.ShopDoorOpen, 309f, 509f, 376f, 932f);
        private static ShopFigure HeroWork => new ShopFigure(ArtKeys.HeroWork, 482f, 1237f, 308.5f, 1236f, 266.7f, 202.8f);
        private static ShopFigure HeroTalk => new ShopFigure(ArtKeys.HeroTalk, 506f, 1241f, 344.9f, 1240f, 272.5f, 203.44f);
        private static ShopFigure HeroGive => new ShopFigure(ArtKeys.HeroGive, 573f, 1241f, 415.8f, 1240f, 343.5f, 203.44f);
        private static ShopFigure HeroArrive => new ShopFigure(ArtKeys.HeroArrive, 571f, 1208f, 340.3f, 1207f, 308.3f, 198.16f);
        private static ShopFigure HeroGreet => new ShopFigure(ArtKeys.HeroGreet, 648f, 1225f, 488f, 1218f, 235.5f, 199.92f);
        private static ShopFigure CatSit => new ShopFigure(ArtKeys.Cat, 433f, 512f, 230.6f, 511f, 211.6f, 81.76f);
        private static ShopFigure CatLook => new ShopFigure(ArtKeys.JasperLook, 394f, 544f, 259.9f, 539f, 182.3f, 89.6f);
        private static ShopFigure CatWet => new ShopFigure(ArtKeys.JasperWet, 389f, 512f, 177.7f, 511f, 167.4f, 83.44f);
        private static ShopFigure TobiasAsk => new ShopFigure(ArtKeys.TobiasAsk, 541f, 1105f, 170f, 1098f, 310.1f, 180.72f);
        private static ShopFigure TobiasThanks => new ShopFigure(ArtKeys.TobiasThanks, 620f, 1116f, 171.8f, 1109f, 252.8f, 182.48f);
        private static ShopFigure Greta => new ShopFigure(ArtKeys.GretaEnter, 504f, 1141f, 256.7f, 1134f, 246.4f, 186.48f);
        private static ShopFigure Brew => new ShopFigure(ArtKeys.OrderBrew, 308f, 512f, 154f, 512f);
        private static ShopFigure Love => new ShopFigure(ArtKeys.PotionLove, 396f, 512f, 198f, 512f);

        public static void Compose(ShopStage stage, ShopCast cast, ShopScene scene, Guest guest)
        {
            stage.Clear();
            cast.Clear();
            switch (scene)
            {
                case ShopScene.ArrivalLetter:
                    Letter(stage, cast);
                    break;
                case ShopScene.ArrivalDoor:
                    Greeting(stage, cast);
                    break;
                case ShopScene.ArrivalInside:
                    Inside(stage, cast);
                    break;
                case ShopScene.Knock:
                    Knock(stage, cast);
                    break;
                case ShopScene.Door:
                    AtDoor(stage, cast, guest);
                    break;
                case ShopScene.Counter:
                    AtCounter(stage, cast, guest);
                    break;
                case ShopScene.Request:
                case ShopScene.Details:
                    Asking(stage, cast, guest, true);
                    break;
                case ShopScene.Waiting:
                    Asking(stage, cast, guest, false);
                    break;
                case ShopScene.Underway:
                    Underway(stage, cast);
                    break;
                case ShopScene.Handover:
                case ShopScene.Result:
                    HandOver(stage, cast, guest, scene == ShopScene.Handover);
                    break;
            }
        }

        private static void Letter(ShopStage stage, ShopCast cast)
        {
            stage.Camera(0f, 752f, 740f);
            stage.CameraKey(2.6f, 0f, 720f, 760f);
            stage.Add(Street, GroundX, GroundY, BackScale, false, BackParallax);
            stage.AddSoft(ShopStage.Tint.Shadow, StreetHeroX - 10f, StreetHeroY - 4f, 170f, 30f, 0.4f);
            cast.Hero = stage.Add(HeroArrive, StreetHeroX, StreetHeroY, StreetHeroScale, true);
        }

        private static void Greeting(ShopStage stage, ShopCast cast)
        {
            stage.Camera(0f, 752f, 760f);
            stage.CameraKey(0.7f, 120f, 520f, 930f);
            stage.Add(Street, GroundX, GroundY, BackScale, false, BackParallax);
            stage.AddSoft(ShopStage.Tint.Shadow, WetCatX, WetCatY - 4f, 120f, 22f, 0.45f);
            cast.Cat = stage.Add(CatWet, WetCatX, WetCatY, WetCatScale);
            stage.AddSoft(ShopStage.Tint.Shadow, GreetX, GreetY - 4f, 190f, 32f, 0.4f);
            cast.Hero = stage.Add(HeroGreet, GreetX, GreetY, GreetScale);
        }

        private static void Inside(ShopStage stage, ShopCast cast)
        {
            stage.Camera(0f, 620f, 760f);
            stage.CameraKey(0.8f, 0f, 700f, 780f);
            Room(stage);
            stage.Add(Door, GroundX, GroundY, BackScale, false, BackParallax);
            stage.Add(Counter, GroundX, GroundY, 1f);
            CatShadow(stage, CatX);
            cast.Cat = stage.Add(CatWet, CatX, CatY, CatScale);
            cast.Hero = stage.Add(HeroArrive, InsideX, InsideY, InsideScale);
            cast.Hero.X.Hold(InsideFromX).Key(0.8f, InsideX);
        }

        private static void Knock(ShopStage stage, ShopCast cast)
        {
            stage.Camera(0f, 752f, 720f);
            stage.CameraKey(2.2f, 0f, 710f, 732f);
            Room(stage);
            cast.Hero = stage.Add(HeroWork, HeroX, HeroY, HeroScale);
            stage.Add(Counter, GroundX, GroundY, 1f);
            CatShadow(stage, CatX);
            cast.Cat = stage.Add(CatSit, CatX, CatY, CatScale);
            stage.AddSoft(ShopStage.Tint.Glow, 100f, 640f, 150f, 260f, 0f).Alpha.Key(0.6f, 0f).Key(0.9f, 0.34f).Key(1.2f, 0.12f).Key(1.5f, 0.26f);
        }

        private static void AtDoor(ShopStage stage, ShopCast cast, Guest guest)
        {
            bool greta = guest == Guest.Greta;
            stage.Camera(0f, 752f, 720f);
            if (greta)
            {
                stage.CameraKey(0.6f, 0f, 640f, 760f);
            }
            else
            {
                stage.CameraKey(0.6f, 0f, 420f, 720f);
            }

            Room(stage);
            stage.Add(Door, GroundX, GroundY, BackScale, false, BackParallax).Alpha.Hold(0f).Key(greta ? 0.3f : 0.4f, 0f).Key(greta ? 0.55f : 0.6f, 1f);
            cast.Guest = greta ? stage.Add(Greta, GretaDoorX, DoorY, GretaDoorScale) : stage.Add(TobiasAsk, DoorX, DoorY, DoorScale);
            cast.Guest.Alpha.Hold(0f).Key(greta ? 0.5f : 0.55f, 0f).Key(greta ? 0.75f : 0.8f, 1f);
            cast.Hero = stage.Add(greta ? HeroTalk : HeroWork, HeroX, HeroY, HeroScale);
            stage.Add(Counter, GroundX, GroundY, 1f);
            CatShadow(stage, CatX);
            cast.Cat = stage.Add(CatLook, CatX, CatY, CatScale);
            if (!greta)
            {
                cast.Cat.Alpha.Hold(0f).Key(0.3f, 0f).Key(0.4f, 1f);
                stage.Add(CatSit, CatX, CatY, CatScale).Alpha.Hold(1f).Key(0.3f, 1f).Key(0.4f, 0f);
            }
        }

        private static void AtCounter(ShopStage stage, ShopCast cast, Guest guest)
        {
            stage.Camera(0f, 690f, 800f);
            stage.CameraKey(1.3f, 8f, 650f, 812f);
            Room(stage);
            cast.Hero = stage.Add(HeroTalk, HeroX, HeroY, HeroScale);
            if (guest != Guest.Greta)
            {
                cast.Hero.Alpha.Hold(0f).Key(0.15f, 0f).Key(0.4f, 1f);
                stage.Add(HeroWork, HeroX, HeroY, HeroScale).Alpha.Hold(1f).Key(0.15f, 1f).Key(0.4f, 0f);
            }

            stage.Add(Counter, GroundX, GroundY, 1f);
            CatShadow(stage, CatX);
            cast.Cat = stage.Add(CatLook, CatX, CatY, CatScale);
            cast.Guest = AtCounterGuest(stage, guest);
        }

        private static void Asking(ShopStage stage, ShopCast cast, Guest guest, bool close)
        {
            if (close)
            {
                stage.Camera(8f, 650f, 812f);
            }
            else
            {
                stage.Camera(0f, 752f, 720f);
            }

            Room(stage);
            cast.Hero = stage.Add(HeroTalk, HeroX, HeroY, HeroScale);
            stage.Add(Counter, GroundX, GroundY, 1f);
            CatShadow(stage, CatX);
            cast.Cat = stage.Add(CatLook, CatX, CatY, CatScale);
            cast.Guest = AtCounterGuest(stage, guest);
            if (close && guest == Guest.Tobias)
            {
                cast.Guest.Y.Key(0.6f, GuestY - 8f).Key(1.2f, GuestY).Key(1.8f, GuestY - 8f).Key(2.4f, GuestY);
            }
        }

        private static void Underway(ShopStage stage, ShopCast cast)
        {
            stage.Camera(0f, 752f, 720f);
            Room(stage);
            cast.Hero = stage.Add(HeroWork, HeroX, HeroY, HeroScale);
            stage.Add(Counter, GroundX, GroundY, 1f);
            CatShadow(stage, CatX);
            cast.Cat = stage.Add(CatSit, CatX, CatY, CatScale);
        }

        private static void HandOver(ShopStage stage, ShopCast cast, Guest guest, bool play)
        {
            if (guest == Guest.None)
            {
                stage.Camera(0f, 752f, 720f);
                Room(stage);
                cast.Hero = stage.Add(HeroTalk, HeroX, HeroY, HeroScale);
                stage.Add(Counter, GroundX, GroundY, 1f);
                CatShadow(stage, CatX);
                cast.Cat = stage.Add(CatSit, CatX, CatY, CatScale);
                return;
            }

            stage.Camera(play ? 8f : 70f, play ? 650f : 520f, play ? 812f : 820f);
            if (play)
            {
                stage.CameraKey(0.6f, 70f, 520f, 820f);
            }

            Room(stage);
            cast.Hero = stage.Add(HeroGive, HeroX, HeroY, HeroScale);
            stage.Add(Counter, GroundX, GroundY, 1f);
            CatShadow(stage, CatHandoverX);
            cast.Cat = stage.Add(CatSit, CatHandoverX, CatY, CatScale);
            cast.Guest = guest == Guest.Greta ? stage.Add(Greta, GretaX, GuestY, GretaScale) : stage.Add(TobiasThanks, GuestX, GuestY, GuestScale);
            bool greta = guest == Guest.Greta;
            float takenX = greta ? CounterFlaskX : FlaskTakenX;
            float takenY = greta ? CounterFlaskY : FlaskTakenY;
            ShopLayer shadow = stage.AddSoft(ShopStage.Tint.Shadow, takenX, takenY + 2f, 46f, 12f, 0.3f);
            ShopLayer flask = stage.Add(greta ? Love : Brew, takenX, takenY, FlaskScale);
            if (!play)
            {
                return;
            }

            shadow.Alpha.Hold(0f).Key(1f, 0f).Key(1.2f, 0.3f);
            flask.X.Hold(FlaskHandX).Key(0.45f, FlaskHandX).Key(1.15f, takenX);
            flask.Y.Hold(FlaskHandY).Key(0.45f, FlaskHandY).Key(1.15f, takenY);
            stage.AddSoft(ShopStage.Tint.Spark, takenX, takenY - 40f, 160f, 160f, 0f).Alpha.Key(1.1f, 0f).Key(1.3f, 0.8f).Key(1.8f, 0f);
        }

        private static ShopLayer AtCounterGuest(ShopStage stage, Guest guest)
        {
            switch (guest)
            {
                case Guest.Tobias:
                    return stage.Add(TobiasAsk, GuestX, GuestY, GuestScale);
                case Guest.Greta:
                    return stage.Add(Greta, GretaX, GuestY, GretaScale);
                default:
                    return null;
            }
        }

        private static void Room(ShopStage stage)
        {
            stage.Add(Plate, GroundX, GroundY, BackScale, false, BackParallax);
        }

        private static void CatShadow(ShopStage stage, float x)
        {
            stage.AddSoft(ShopStage.Tint.Shadow, x, CatY - 6f, 150f, 26f, 0.34f);
        }
    }
}
