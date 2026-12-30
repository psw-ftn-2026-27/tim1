using Shared.Domain.Exceptions;
using ContractPostcardFrame = Games.Contracts.PostcardFrame;

namespace Social.Application.Postcards;

/// <summary>Turns the frame Games returns into Social's own, for every group that shows postcards.</summary>
public static class PostcardFrameMapping
{
    public static PostcardFrame? ToOwnFrame(ContractPostcardFrame? frame)
    {
        return frame switch
        {
            null => null,
            ContractPostcardFrame.Gilded => PostcardFrame.Gilded,
            ContractPostcardFrame.Botanical => PostcardFrame.Botanical,
            ContractPostcardFrame.Copper => PostcardFrame.Copper,
            ContractPostcardFrame.Walnut => PostcardFrame.Walnut,
            ContractPostcardFrame.Porcelain => PostcardFrame.Porcelain,
            ContractPostcardFrame.Airmail => PostcardFrame.Airmail,
            _ => throw new DomainException($"Postcard frame {frame} is not known to Social.")
        };
    }
}
