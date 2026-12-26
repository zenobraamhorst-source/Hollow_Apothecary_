using System.Collections.Generic;
using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        // Identity-based, never based on Human/Imitator/Entity: clothing cannot reveal the result.
        private enum CustomerCut { Tailored, Cardigan, Blouse, Knit, Raincoat, WorkJacket }
        private readonly struct CustomerOutfit
        {
            public readonly CustomerCut Cut;
            public readonly string Fabric, BottomFabric, InsertFabric;
            public readonly Color32 Top, Bottom, Insert;
            public readonly float Hem, SkirtHem, Waist;
            public CustomerOutfit(CustomerCut cut, string fabric, string bottomFabric, string insertFabric,
                Color32 top, Color32 bottom, Color32 insert, float hem, float skirtHem, float waist)
            { Cut=cut; Fabric=fabric; BottomFabric=bottomFabric; InsertFabric=insertFabric;
                Top=top; Bottom=bottom; Insert=insert; Hem=hem; SkirtHem=skirtHem; Waist=waist; }
        }
        private static readonly CustomerOutfit[] CustomerOutfits = {
            new CustomerOutfit(CustomerCut.Cardigan,"Knit","Plaid","Cotton",Rgb(115,97,77),Rgb(71,67,61),Rgb(186,174,151),.95f,.48f,.89f), // Noor
            new CustomerOutfit(CustomerCut.Blouse,"Floral","Twill","Cotton",Rgb(175,153,148),Rgb(61,62,70),Rgb(169,152,146),.99f,0f,.91f), // Mara
            new CustomerOutfit(CustomerCut.WorkJacket,"Twill","Twill","Cotton",Rgb(83,91,78),Rgb(54,58,56),Rgb(128,117,99),.90f,0f,1f), // Bas
            new CustomerOutfit(CustomerCut.Knit,"Knit","Wool","Knit",Rgb(142,122,103),Rgb(79,71,68),Rgb(116,97,83),.99f,.52f,.96f), // Ada
            new CustomerOutfit(CustomerCut.Tailored,"Wool","Wool","Cotton",Rgb(79,85,101),Rgb(65,69,82),Rgb(148,140,123),.86f,0f,1f), // Wim
            new CustomerOutfit(CustomerCut.Knit,"Knit","Twill","Knit",Rgb(98,92,76),Rgb(69,77,91),Rgb(78,73,61),.98f,0f,.99f), // Daan
            new CustomerOutfit(CustomerCut.Blouse,"Cotton","Plaid","Cotton",Rgb(165,125,104),Rgb(74,77,70),Rgb(155,113,96),1.01f,.55f,.88f), // Cato
            new CustomerOutfit(CustomerCut.Raincoat,"Rainwear","Twill","Cotton",Rgb(73,85,96),Rgb(65,65,58),Rgb(58,67,76),.82f,0f,1.02f), // Ivo
            new CustomerOutfit(CustomerCut.Cardigan,"Knit","Wool","Floral",Rgb(96,83,75),Rgb(66,59,61),Rgb(177,159,153),.91f,.46f,.98f), // Ella
            new CustomerOutfit(CustomerCut.WorkJacket,"Plaid","Twill","Cotton",Rgb(88,103,88),Rgb(57,61,73),Rgb(137,128,112),.94f,0f,1f), // Sef
            new CustomerOutfit(CustomerCut.Raincoat,"Rainwear","Twill","Cotton",Rgb(101,83,104),Rgb(70,74,79),Rgb(69,56,74),.88f,0f,.90f) // Fien
        };
        private Material customerTrousers, customerSkirtMat, customerInsert, customerBinding, customerFastener;
        private readonly Dictionary<string,Texture2D> customerCloth = new Dictionary<string,Texture2D>();
        private void BuildWardrobeMaterials(Texture2D fallback)
        {
            foreach(string fabric in new[]{"Wool","Knit","Cotton","Rainwear","Twill","Plaid","Floral"})
                customerCloth[fabric] = SurfaceTexture("Customer"+fabric) ?? fallback;
            customerTrousers=MakeMaterial(Color.white,.075f,fallback);
            customerSkirtMat=MakeMaterial(Color.white,.075f,fallback);
            customerInsert=MakeMaterial(Color.white,.065f,fallback);
            customerBinding=MakeMaterial(Color.white,.07f,fallback);
            customerFastener=MakeMaterial(new Color32(98,92,82,255),.20f);
        }

        private void ApplyWardrobe(int index)
        {
            CustomerOutfit outfit = CustomerOutfits[index];
            coat.color=outfit.Top; coat.mainTexture=Resources.Load<Texture2D>("Customers30/Garment" + index.ToString("D2"));
            coat.SetFloat("_Glossiness",outfit.Cut==CustomerCut.Raincoat?.18f:.065f);
            customerInsert.color=outfit.Insert; customerInsert.mainTexture=customerCloth[outfit.InsertFabric];
            customerBinding.color=Color.Lerp(outfit.Top,new Color32(45,40,36,255),.24f);
            customerBinding.mainTexture=customerCloth[outfit.Fabric];
            customerTrousers.color=outfit.SkirtHem>0?new Color32(47,44,43,255):outfit.Bottom;
            customerTrousers.mainTexture=customerCloth[outfit.SkirtHem>0?"Cotton":outfit.BottomFabric];
            customerSkirtMat.color=outfit.Bottom; customerSkirtMat.mainTexture=customerCloth[outfit.BottomFabric];
            lining.color=Color.Lerp(outfit.Top,new Color32(43,39,34,255),.39f); lining.mainTexture=customerCloth[outfit.Fabric];
        }
    }
}
