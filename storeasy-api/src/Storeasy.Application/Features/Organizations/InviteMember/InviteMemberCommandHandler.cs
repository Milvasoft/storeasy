using Milvasoft.Components.CQRS.Command;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Milvasoft.Interception.Interceptors.Logging;
using Storeasy.Application.Dtos.OrganizationDtos;
using Storeasy.Application.Utils.Helpers;
using Storeasy.Domain.Organizations;

namespace Storeasy.Application.Features.Organizations.InviteMember;

/// <summary>
/// Handles <see cref="InviteMemberCommand"/>. A previous pending invitation for the same e-mail is revoked, so only the
/// newest link works. The invitation e-mail goes out after the writes (best effort; the token is also returned).
/// </summary>
/// <param name="InvitationRepository"></param>
/// <param name="MemberRepository"></param>
/// <param name="OrganizationRepository"></param>
/// <param name="RoleRepository"></param>
/// <param name="AccountMailer"></param>
/// <param name="OrganizationAccess"></param>
/// <param name="CurrentUser"></param>
/// <param name="AuditTrail"></param>
/// <param name="TimeProvider"></param>
[Log]
public record InviteMemberCommandHandler(IStoreasyRepositoryBase<OrganizationInvitation> InvitationRepository,
                                         IStoreasyRepositoryBase<OrganizationMember> MemberRepository,
                                         IStoreasyRepositoryBase<Organization> OrganizationRepository,
                                         IStoreasyRepositoryBase<OrganizationRole> RoleRepository,
                                         IAccountMailer AccountMailer,
                                         IOrganizationAccess OrganizationAccess,
                                         ICurrentUser CurrentUser,
                                         IAuditTrail AuditTrail,
                                         TimeProvider TimeProvider) : IInterceptable, ICommandHandler<InviteMemberCommand, InvitationCreatedDto>
{
    private const string _tokenPrefix = "inv_";

    private readonly IStoreasyRepositoryBase<OrganizationInvitation> _invitationRepository = InvitationRepository;
    private readonly IStoreasyRepositoryBase<OrganizationMember> _memberRepository = MemberRepository;
    private readonly IStoreasyRepositoryBase<Organization> _organizationRepository = OrganizationRepository;
    private readonly IStoreasyRepositoryBase<OrganizationRole> _roleRepository = RoleRepository;
    private readonly IAccountMailer _accountMailer = AccountMailer;
    private readonly IOrganizationAccess _organizationAccess = OrganizationAccess;
    private readonly ICurrentUser _currentUser = CurrentUser;
    private readonly IAuditTrail _auditTrail = AuditTrail;
    private readonly TimeProvider _timeProvider = TimeProvider;

    /// <inheritdoc/>
    public async Task<Response<InvitationCreatedDto>> Handle(InviteMemberCommand request, CancellationToken cancellationToken)
    {
        if (request.Role == OrgRole.Owner)
            return Response<InvitationCreatedDto>.Error(null, MessageKey.OrganizationForbidden);

        var target = await _roleRepository.ResolveRoleAsync(request.OrganizationId, request.Role, request.CustomRoleId, cancellationToken);

        if (target == null)
            return Response<InvitationCreatedDto>.Error(null, MessageKey.OrganizationRoleNotFound);

        if (_organizationAccess.Current == null || !OrgRoleRules.CanAssign(_organizationAccess.Current, null, target))
            return Response<InvitationCreatedDto>.Error(null, MessageKey.OrganizationForbidden);

        var email = request.Email.Trim();
        var normalizedEmail = email.ToUpperInvariant();

        var alreadyMember = await _memberRepository.GetFirstOrDefaultAsync(m => m.OrganizationId == request.OrganizationId && m.User.NormalizedEmail == normalizedEmail,
                                                                           projection: m => (int?)m.Id,
                                                                           cancellationToken: cancellationToken);

        if (alreadyMember.HasValue)
            return Response<InvitationCreatedDto>.Error(null, MessageKey.OrganizationAlreadyMember);

        var now = _timeProvider.GetUtcNow().UtcDateTime;

        await _invitationRepository.ExecuteUpdateAsync(i => i.OrganizationId == request.OrganizationId && i.NormalizedEmail == normalizedEmail && i.AcceptDate == null && i.RevokeDate == null,
                                                       new Milvasoft.DataAccess.EfCore.Utils.SetPropertyBuilder<OrganizationInvitation>().SetPropertyValue(i => i.RevokeDate, now),
                                                       cancellationToken);

        var token = SecureTokens.Create(_tokenPrefix);

        var invitation = new OrganizationInvitation
        {
            OrganizationId = request.OrganizationId,
            Email = email,
            NormalizedEmail = normalizedEmail,
            Role = target.Role,
            CustomRoleId = target.CustomRoleId,
            TokenHash = SecureTokens.Hash(token),
            ExpiryDate = now.Add(OrganizationInvitation.Lifetime),
            InviterUserId = _currentUser.GetRequiredUserId<int>(),
        };

        await _invitationRepository.AddAsync(invitation, cancellationToken);

        await _auditTrail.WriteAsync(request.OrganizationId, AuditAction.MemberInvited, invitation.Id.ToString(), $"{email} invited as {OrgRoleRules.Describe(target.Role, target.CustomRoleId)}.", cancellationToken: cancellationToken);

        var organizationName = await _organizationRepository.GetFirstOrDefaultAsync(o => o.Id == request.OrganizationId, projection: o => o.Name, cancellationToken: cancellationToken);

        var customRoleName = target.CustomRoleId == null
            ? null
            : await _roleRepository.GetFirstOrDefaultAsync(r => r.Id == target.CustomRoleId.Value, projection: r => r.Name, cancellationToken: cancellationToken);

        await _accountMailer.SendInvitationAsync(new InvitationMail(email, organizationName, _currentUser.UserName, target.Role, customRoleName, token), cancellationToken);

        return Response<InvitationCreatedDto>.Success(new InvitationCreatedDto { Id = invitation.Id, Token = token, ExpiryDate = invitation.ExpiryDate });
    }
}
