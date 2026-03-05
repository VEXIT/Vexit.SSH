/*************************************************************
 *
 *  Copyright    : © VEXIT 2025, www.vexit.com
 *  Author       : Vex Tatarevic
 *  Date Created : 2025-12-18 - SSH encryption algorithm smart enum
 *  Date Updated :
 *
 *************************************************************/

using Vexit.Common.BaseClasses;

namespace Vexit.SSH.Enums;

/// <summary>
/// Smart enum wrapper for <see cref="EncryptionAlgoEnum"/> providing string helpers.
/// Instances are auto-generated from enum values.
/// </summary>
public sealed class EncryptionAlgoSE : SmartEnumBase<EncryptionAlgoEnum, EncryptionAlgoSE>
{
    public static EncryptionAlgoSE Ed25519 => FromEnum(EncryptionAlgoEnum.Ed25519);
    public static EncryptionAlgoSE Rsa => FromEnum(EncryptionAlgoEnum.Rsa);

    private EncryptionAlgoSE(EncryptionAlgoEnum enumValue, string name) : base(enumValue, name) { }
}

public enum EncryptionAlgoEnum
{
    Ed25519 = 1,
    Rsa = 2
}