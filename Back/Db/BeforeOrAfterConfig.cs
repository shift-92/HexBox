using Microsoft.EntityFrameworkCore.ChangeTracking;
using NetTools;
using System.Net;

namespace Back.Db;

public static class BeforeOrAfterConfig
{
    public static void Configure()
    {
        Register<Agreement>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<HardwareMain>(x => x.PurchaseId.Equals(model.Id) || x.SupportId.Equals(model.Id), Agreement.OBJECT_NAME);
            }
        });
        Register<Contragent>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<Agreement>(x => x.ContragentId.Equals(model.Id), Contragent.OBJECT_NAME);
            }
        });
        Register<SupportType>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<HardwareMain>(x => x.SupportTypeId.Equals(model.Id), SupportType.OBJECT_NAME);
            }
        });
        Register<AgreementType>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<Agreement>(x => x.TypeId.Equals(model.Id), AgreementType.OBJECT_NAME);
            }
        });
        Register<BackupPolicy>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<Vm>(x => x.BackupPolicyId.HasValue && x.BackupPolicyId.Value.Equals(model.Id), BackupPolicy.OBJECT_NAME);
            }
        });
        Register<BackupType>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<Vm>(x => x.BackupTypeId.HasValue && x.BackupTypeId.Value.Equals(model.Id), BackupType.OBJECT_NAME);
            }
        });
        Register<ClusterMethod>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<Cluster>(x => x.MethodId.Equals(model.Id), ClusterMethod.OBJECT_NAME);
            }
        });
        Register<CpuType>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<HardwareServer>(x => x.CpuTypeId.Equals(model.Id), CpuType.OBJECT_NAME);
                await parameter.Context.NeverDeleteUsed<HardwareBackup>(x => x.CpuTypeId.Equals(model.Id), CpuType.OBJECT_NAME);
                await parameter.Context.NeverDeleteUsed<HardwareOther>(x => x.CpuTypeId.Equals(model.Id), CpuType.OBJECT_NAME);
            }
        });
        Register<Os>(async (model, state, parameter) =>
        {
            if (parameter.IsCatalogCommand && (state == EntityState.Added || parameter.Context.Entry(model).Property(x => x.Type).IsModified) && !Enum.IsDefined(model.Type))
                throw new Extensions.ValidationException([new ValidationError { Field = nameof(Os.Type), Message = "Выберите тип ОС из списка." }]);
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<HardwareServer>(x => x.OsId.Equals(model.Id), Os.OBJECT_NAME);
                await parameter.Context.NeverDeleteUsed<Vm>(x => x.OsId.Equals(model.Id), Os.OBJECT_NAME);
                await parameter.Context.NeverDeleteUsed<HardwareBackup>(x => x.OsId.Equals(model.Id), Os.OBJECT_NAME);
                await parameter.Context.NeverDeleteUsed<HardwareOther>(x => x.OsId.Equals(model.Id), Os.OBJECT_NAME);
            }
        });
        Register<RaidType>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<HardwareShd>(x => x.RaidId.Equals(model.Id), RaidType.OBJECT_NAME);
                await parameter.Context.NeverDeleteUsed<HardwareBackup>(x => x.RaidId.Equals(model.Id), RaidType.OBJECT_NAME);
            }
        });
        Register<RamType>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<HardwareServer>(x => x.RamTypeId.Equals(model.Id), RamType.OBJECT_NAME);
                await parameter.Context.NeverDeleteUsed<HardwareBackup>(x => x.RamTypeId.Equals(model.Id), RamType.OBJECT_NAME);
                await parameter.Context.NeverDeleteUsed<HardwareOther>(x => x.RamTypeId.Equals(model.Id), RamType.OBJECT_NAME);
            }
        });
        Register<Site>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<HardwareMain>(x => x.SiteId.Equals(model.Id), Site.OBJECT_NAME);
            }
        });
        Register<SiteType>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<Site>(x => x.TypeId.Equals(model.Id), SiteType.OBJECT_NAME);
            }
        });
        Register<Usage>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<Vm>(x => x.UsageId.Equals(model.Id), Usage.OBJECT_NAME);
            }
        });
        Register<HardwareMain>(async (model, state, parameter) =>
        {
            var modelId = parameter.Context.Entry(model).Property(x => x.ModelId);
            if (parameter.IsCatalogCommand && state == EntityState.Modified && modelId.IsModified && modelId.OriginalValue != model.ModelId)
            {
                var models = parameter.Context.Set<HardwareModel>();
                if (!await models.AnyAsync(next => next.Id == model.ModelId &&
                    models.Any(previous => previous.Id == modelId.OriginalValue && previous.TypeId == next.TypeId)))
                    throw new Extensions.ValidationException([new ValidationError { Field = nameof(HardwareMain.ModelId),
                        Message = "Выберите модель того же типа оборудования." }]);
            }
            if (state == EntityState.Deleted)
            {
                foreach (var item in await parameter.Context.Set<HardwareServer>().Where(x => x.Id.Equals(model.Id)).ToArrayAsync()) parameter.Context.Set<HardwareServer>().Remove(item);
                foreach (var item in await parameter.Context.Set<HardwareShd>().Where(x => x.Id.Equals(model.Id)).ToArrayAsync()) parameter.Context.Set<HardwareShd>().Remove(item);
                foreach (var item in await parameter.Context.Set<HardwareSan>().Where(x => x.Id.Equals(model.Id)).ToArrayAsync()) parameter.Context.Set<HardwareSan>().Remove(item);
                foreach (var item in await parameter.Context.Set<HardwareBackup>().Where(x => x.Id.Equals(model.Id)).ToArrayAsync()) parameter.Context.Set<HardwareBackup>().Remove(item);
                foreach (var item in await parameter.Context.Set<HardwareOther>().Where(x => x.Id.Equals(model.Id)).ToArrayAsync()) parameter.Context.Set<HardwareOther>().Remove(item);
            }

            if (state == EntityState.Added)
            {
                var hardwareModel = await parameter.Context.Set<HardwareModel>().AsNoTracking().FirstOrDefaultAsync(x => x.Id.Equals(model.ModelId)) ?? throw new ValidationException(nameof(model.ModelId), "Не указана модель оборудования.");
                if (hardwareModel.TypeId == EnumHardwareType.ServerBlade.ToGuid() || hardwareModel.TypeId == EnumHardwareType.ServerRack.ToGuid()) model.Server ??= new() { OsId = DefaultGuid.ND, CpuTypeId = DefaultGuid.ND, RamTypeId = DefaultGuid.ND };
                if (hardwareModel.TypeId == EnumHardwareType.Shd.ToGuid()) model.Shd ??= new() { ManagerLink = "не указано", DiskTypeId = DefaultGuid.ND, RaidId = DefaultGuid.ND, TierId = DefaultGuid.ND };
                if (hardwareModel.TypeId == EnumHardwareType.San.ToGuid()) model.San ??= new();
                if (hardwareModel.TypeId == EnumHardwareType.ServerBackup.ToGuid()) model.Backup ??= new() { OsId = DefaultGuid.ND, CpuTypeId = DefaultGuid.ND, RamTypeId = DefaultGuid.ND, RaidId = DefaultGuid.ND };
                if (hardwareModel.TypeId == EnumHardwareType.Chassis.ToGuid() || hardwareModel.TypeId == EnumHardwareType.Crypt.ToGuid() || hardwareModel.TypeId == EnumHardwareType.TapeLibrary.ToGuid()) model.Other ??= new();
            }
        });
        Register<HardwareBackup>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<Ip>(x => x.BackupId.HasValue && x.BackupId.Value.Equals(model.Id), HardwareBackup.OBJECT_NAME);
            }
        });
        Register<HardwareModel>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<HardwareMain>(x => x.ModelId.Equals(model.Id), HardwareModel.OBJECT_NAME);
            }

            if (state == EntityState.Modified)
            {
                // Нельзя сменить тип у модели, которая уже используется
                var entry = parameter.Context.Entry(model);
                var typeProperty = entry.Property(x => x.TypeId);
                if (typeProperty.IsModified && await parameter.Context.Set<HardwareMain>().AnyAsync(x => x.ModelId.Equals(model.Id)))
                    throw new Extensions.ValidationException([new ValidationError { Field = nameof(HardwareModel.TypeId), Message = "Нельзя изменить тип модели, пока она используется оборудованием." }]);
            }
        });
        Register<HardwareOther>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<Ip>(x => x.OtherId.HasValue && x.OtherId.Value.Equals(model.Id), HardwareOther.OBJECT_NAME);
            }
        });
        Register<HardwareSan>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<Ip>(x => x.SanId.HasValue && x.SanId.Value.Equals(model.Id), HardwareSan.OBJECT_NAME);
            }
        });
        Register<HardwareServer>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<Ip>(x => x.ServerId.HasValue && x.ServerId.Value.Equals(model.Id), HardwareServer.OBJECT_NAME);
            }
        });
        Register<HardwareShd>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<ShdLun>(x => x.ShdId.Equals(model.Id), HardwareShd.OBJECT_NAME);
                await parameter.Context.NeverDeleteUsed<Ip>(x => x.ShdId.HasValue && x.ShdId.Value.Equals(model.Id), HardwareShd.OBJECT_NAME);
            }
        });
        Register<HardwareType>(async (model, state, parameter) =>
        {
            if (state == EntityState.Added)
            {
                if (!HardwareTypeGuid.GetList().Contains(model.Id)) throw new ValidationException(nameof(model.Id), "Тип оборудования должен быть в перечислении.");
            }

            if (state == EntityState.Deleted)
            {
                if (Enum.GetValues<EnumHardwareType>().Any(type => type <= EnumHardwareType.TapeLibrary && type.ToGuid() == model.Id))
                    throw new Extensions.ValidationException([new ValidationError { Field = nameof(HardwareType.Id), Message = "Системный тип оборудования удалить нельзя." }]);
                await parameter.Context.NeverDeleteUsed<HardwareModel>(x => x.TypeId.Equals(model.Id), HardwareType.OBJECT_NAME);
            }
        });
        Register<HardwareUsageType>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<HardwareMain>(x => x.UsageTypeId.Equals(model.Id), HardwareUsageType.OBJECT_NAME);
            }
        });
        Register<HardwareVendor>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<HardwareModel>(x => x.VendorId.Equals(model.Id), HardwareVendor.OBJECT_NAME);
            }
        });
        Register<Ip>(async (model, state, parameter) =>
        {
            var previousTicket = parameter.Context.Entry(model).Property(ip => ip.TicketId).OriginalValue;
            if ((model.TicketId.HasValue && model.TicketId != parameter.ReservationTicketId)
                || (previousTicket.HasValue && previousTicket != parameter.ReservationTicketId))
                throw new ValidationException(nameof(model.TicketId), "Резервом IP управляет заявка.");
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<RuleServerNet>(x => x.TargetId.Equals(model.Id) || x.SourceId.Equals(model.Id), Ip.OBJECT_NAME);
                await parameter.Context.NeverDeleteUsed<RuleExternalNet>(x => x.IpId.Equals(model.Id), Ip.OBJECT_NAME);
                await parameter.Context.NeverDeleteUsed<RuleUserNetAccess>(x => x.IpId.Equals(model.Id), Ip.OBJECT_NAME);
            }

            if (state is EntityState.Added or EntityState.Modified)
            {
                var assigning = parameter.IsCatalogCommand && state == EntityState.Added;
                var ipEntry = parameter.Context.Entry(model);
                var moving = parameter.IsCatalogCommand && state == EntityState.Modified &&
                    DataContextConfig.IpOwners.Any(field => ipEntry.Property(field).IsModified);
                if ((assigning || moving) && new[] { model.VmId, model.ClusterId, model.ServerId, model.SanId, model.ShdId, model.BackupId, model.OtherId }.Count(id => id.HasValue) != 1)
                    throw new Extensions.ValidationException([new ValidationError { Field = nameof(Ip.VmId), Message = "Для назначения IP укажите ровно одного владельца." }]);
                if (moving)
                {
                    var accesses = parameter.Context.Set<RuleUserNetAccess>().Where(link => link.IpId == model.Id);
                    var vms = parameter.Context.Set<Vm>().Where(vm => vm.Id == model.VmId);
                    var clusters = parameter.Context.Set<Cluster>().Where(cluster => cluster.Id == model.ClusterId);
                    if (await accesses.AnyAsync(link => !vms.Any(vm => vm.ItSystemId == link.UserNet.ItSystemId) &&
                        !clusters.Any(cluster => cluster.ItSystemId == link.UserNet.ItSystemId)))
                        throw new ValidationException(nameof(model.Address), "У IP есть пользовательские доступы из другой ИТ-системы.");
                }
                var hasHost = model.ServerId.HasValue || model.BackupId.HasValue || model.ShdId.HasValue || model.SanId.HasValue || model.VmId.HasValue || model.ClusterId.HasValue || model.OtherId.HasValue;
                if (model.TicketId.HasValue && hasHost) throw new ValidationException(nameof(model.TicketId), "Зарезервированный IP не может быть назначен хосту.");
                if (!model.TicketId.HasValue && !hasHost) throw new ValidationException(nameof(model.VmId), "Не указан хост IP адреса.");
                var choosingAddress = assigning || (parameter.IsCatalogCommand && parameter.Context.Entry(model).Property(ip => ip.Address).IsModified);
                if (choosingAddress && (!IPAddress.TryParse(model.Address, out var address) || address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork || address.ToString() != model.Address))
                    throw new Extensions.ValidationException([new ValidationError { Field = nameof(Ip.Address), Message = "Укажите IPv4-адрес в формате 192.168.1.1." }]);
                model.Value = IPAddress.Parse(model.Address).ConvertFromIpAddressToLong();
                if (await parameter.Context.Set<Ip>().AnyAsync(x => x.Id != model.Id && x.Value == model.Value))
                {
                    var message = $"Данный IP адрес '{model.Address}' уже используется.";
                    if (parameter.ReservationTicketId.HasValue) throw new RealDataConflictException(message);
                    throw new ValidationException(nameof(model.Address), message);
                }
                if (!await parameter.Context.Set<Subnet>().AnyAsync(x => x.Start < model.Value && x.End > model.Value && (!choosingAddress || x.Status == EnumSubnetStatus.Active)))
                    throw new Extensions.ValidationException([new ValidationError { Field = nameof(Ip.Address), Message = choosingAddress ? "Адрес не входит в активную подсеть." : "Нет подсети." }]);
            }
        });
        Register<Subnet>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                foreach (var item in await parameter.Context.Set<RuleNetObjectSubnet>().Where(x => x.SubnetId.Equals(model.Id)).ToArrayAsync()) parameter.Context.Set<RuleNetObjectSubnet>().Remove(item);
            }

            if (state is EntityState.Added or EntityState.Modified)
            {
                var range = IPAddressRange.Parse(model.Mask);
                model.Mask = range.ToCidrString();
                model.Start = range.Begin.ConvertFromIpAddressToLong();
                model.End = range.End.ConvertFromIpAddressToLong();
            }
            var entry = parameter.Context.Entry(model);
            if (parameter.IsCatalogCommand && state == EntityState.Modified && entry.Property(x => x.Mask).IsModified)
            {
                if (await Validation.Validation.UncoveredIps(parameter.Context, model).AnyAsync(ip => ip.Value <= model.Start || model.End <= ip.Value))
                    throw new ValidationException(nameof(model.Mask), "Сначала перенесите или удалите IP-адреса, которые останутся без подсети.");
            }
        });
        Register<IpType>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<Ip>(x => x.TypeId.Equals(model.Id), IpType.OBJECT_NAME);
            }
        });
        Register<Vrf>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                foreach (var item in await parameter.Context.Set<Subnet>().Where(x => x.VrfId.Equals(model.Id)).ToArrayAsync()) item.VrfId = null;
            }
        });
        Register<ItSystem>(async (model, state, parameter) =>
        {
            var schema = parameter.Context.Entry(model).Property(system => system.Schema);
            if (!parameter.IsPassportSchemaChange &&
                ((state == EntityState.Added && model.Schema is not null) || (state == EntityState.Modified && schema.IsModified)))
                throw new ValidationException(nameof(model.Schema), "Измените изображение на вкладке «Архитектурная схема» паспорта.");
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<ItSystemTeam>(x => x.ItSystemId.Equals(model.Id), ItSystem.OBJECT_NAME);
                await parameter.Context.NeverDeleteUsed<Vm>(x => x.ItSystemId.Equals(model.Id), ItSystem.OBJECT_NAME);
                await parameter.Context.NeverDeleteUsed<Cluster>(x => x.ItSystemId.Equals(model.Id), ItSystem.OBJECT_NAME);
                await parameter.Context.NeverDeleteUsed<RuleUserNet>(x => x.ItSystemId.Equals(model.Id), ItSystem.OBJECT_NAME);

                foreach (var item in await parameter.Context.Set<ItSystemOwner>().Where(x => x.ItSystemId.Equals(model.Id)).ToArrayAsync()) parameter.Context.Set<ItSystemOwner>().Remove(item);
                foreach (var item in await parameter.Context.Set<ItSystemExploitationPerson>().Where(x => x.ItSystemId.Equals(model.Id)).ToArrayAsync()) parameter.Context.Set<ItSystemExploitationPerson>().Remove(item);
                foreach (var item in await parameter.Context.Set<ItSystemArchitect>().Where(x => x.ItSystemId.Equals(model.Id)).ToArrayAsync()) parameter.Context.Set<ItSystemArchitect>().Remove(item);
                foreach (var item in await parameter.Context.Set<ItSystemAdministrator>().Where(x => x.ItSystemId.Equals(model.Id)).ToArrayAsync()) parameter.Context.Set<ItSystemAdministrator>().Remove(item);
            }
        });
        Register<Role>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                if (RoleGuid.GetList().Contains(model.Id)) throw new ValidationException(nameof(model.Id), $"Невозможно удалить системную роль «{model.Name}».");
                await parameter.Context.NeverDeleteUsed<TicketApproval>(x => x.RoleId.Equals(model.Id), Role.OBJECT_NAME);
                await parameter.Context.NeverDeleteUsed<TicketStatus>(x => x.RoleId.HasValue && x.RoleId.Value.Equals(model.Id), Role.OBJECT_NAME);
                foreach (var item in await parameter.Context.Set<RoleUser>().Where(x => x.RoleId.Equals(model.Id)).ToArrayAsync()) parameter.Context.Set<RoleUser>().Remove(item);
                foreach (var item in await parameter.Context.Set<RoleTeam>().Where(x => x.RoleId.Equals(model.Id)).ToArrayAsync()) parameter.Context.Set<RoleTeam>().Remove(item);
                foreach (var item in await parameter.Context.Set<RoleService>().Where(x => x.RoleId.Equals(model.Id)).ToArrayAsync()) parameter.Context.Set<RoleService>().Remove(item);
                foreach (var item in await parameter.Context.Set<RoleAccess>().Where(x => x.RoleId.Equals(model.Id)).ToArrayAsync()) parameter.Context.Set<RoleAccess>().Remove(item);
            }

            if (state == EntityState.Modified)
            {
                var entry = parameter.Context.Entry(model);
                var nameProperty = entry.Property(x => x.Name);
                if (nameProperty.IsModified && RoleGuid.GetList().Contains(model.Id)) throw new ValidationException(nameof(model.Name), $"Невозможно обновить название системной роли «{nameProperty.OriginalValue}».");
            }
        });
        Register<RoleAccess>((model, state, parameter) =>
        {
            if (state is EntityState.Added or EntityState.Modified && !RoleGuid.AllowsCustomAccesses(model.RoleId))
                throw new ValidationException(nameof(model.RoleId), "Права этой системной роли заданы приложением.");
            return Task.CompletedTask;
        });
        Register<RoleService>((model, state, parameter) =>
        {
            if (state == EntityState.Added || state == EntityState.Modified && parameter.Context.Entry(model).Property(x => x.RoleId).IsModified)
            {
                if (RestrictedRoleName(model.RoleId) is { } roleName)
                    throw new ValidationException(nameof(model.RoleId), $"Сервис нельзя вручную добавить в роль «{roleName}».");
            }
            return Task.CompletedTask;
        });
        Register<RoleTeam>((model, state, parameter) =>
        {
            if (state == EntityState.Added || state == EntityState.Modified && parameter.Context.Entry(model).Property(x => x.RoleId).IsModified)
            {
                if (RestrictedRoleName(model.RoleId) is { } roleName)
                    throw new ValidationException(nameof(model.RoleId), $"Команду нельзя вручную добавить в роль «{roleName}».");
            }
            return Task.CompletedTask;
        });
        Register<RoleUser>((model, state, parameter) =>
        {
            if (state == EntityState.Added || state == EntityState.Modified && parameter.Context.Entry(model).Property(x => x.RoleId).IsModified)
            {
                if (RestrictedRoleName(model.RoleId) is { } roleName)
                    throw new ValidationException(nameof(model.RoleId), $"Пользователя нельзя вручную добавить в роль «{roleName}».");
            }
            return Task.CompletedTask;
        });
        Register<RuleExternalNet>(async (model, state, parameter) =>
        {
            if (state != EntityState.Deleted)
            {
                await ValidateAssignedIps(parameter, model.IpId);
                if (parameter.IsCatalogCommand) ValidateCatalogPorts(parameter.Context.Entry(model), model.PortType, model.StartPort, model.EndPort);
            }
            if (state == EntityState.Deleted)
            {
                foreach (var item in await parameter.Context.Set<RuleExternalIp>().Where(x => x.RuleId.Equals(model.Id)).ToArrayAsync()) parameter.Context.Set<RuleExternalIp>().Remove(item);
            }
        });
        Register<RuleExternalIp>((model, state, parameter) =>
        {
            if (state is EntityState.Added or EntityState.Modified && parameter.IsCatalogCommand && RuleRanges.AddressesReversed(model.Ip, model.EndIp))
                throw new Extensions.ValidationException([new ValidationError { Field = nameof(model.EndIp),
                    Message = "Конец диапазона предшествует началу. Проверьте актуальные адреса." }]);
            return Task.CompletedTask;
        });
        Register<RuleNetObject>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<RuleServerNet>(x => x.ObjectTargetId.Equals(model.Id) || x.ObjectSourceId.Equals(model.Id), RuleNetObject.OBJECT_NAME);
                await parameter.Context.NeverDeleteUsed<RuleNetObjectSubnet>(x => x.ObjectId.Equals(model.Id), RuleNetObject.OBJECT_NAME);
            }
        });
        Register<RuleNetObjectSubnet>(async (model, state, parameter) =>
        {
            if (parameter.IsCatalogCommand && state is EntityState.Added or EntityState.Modified &&
                await parameter.Context.Set<RuleNetObjectSubnet>().AnyAsync(link => link.Id != model.Id && link.ObjectId == model.ObjectId && link.SubnetId == model.SubnetId))
                throw new Extensions.ValidationException([new ValidationError { Field = nameof(model.SubnetId),
                    Message = "Эта подсеть уже привязана к сетевому объекту." }]);
        });
        Register<RuleServerNet>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted) return;
            await ValidateAssignedIps(parameter, model.SourceId, model.TargetId);
            if (model.ObjectSourceId.HasValue && model.SourceId.HasValue) throw new ValidationException(nameof(model.SourceId), "Нельзя указать сразу два источника.");
            if (!model.ObjectSourceId.HasValue && !model.SourceId.HasValue) throw new ValidationException(nameof(model.SourceId), "Не указан источник.");
            if (model.ObjectTargetId.HasValue && model.TargetId.HasValue) throw new ValidationException(nameof(model.TargetId), "Нельзя указать сразу два назначения.");
            if (!model.ObjectTargetId.HasValue && !model.TargetId.HasValue) throw new ValidationException(nameof(model.TargetId), "Не указано назначение.");
            if (parameter.IsCatalogCommand && (state == EntityState.Added || parameter.Context.Entry(model).Properties.Any(p => p.IsModified && p.Metadata.IsForeignKey())) &&
                (model.SourceId.HasValue && model.SourceId == model.TargetId ||
                 model.ObjectSourceId.HasValue && model.ObjectSourceId == model.ObjectTargetId))
                throw new ValidationException(model.TargetId.HasValue ? nameof(model.TargetId) : nameof(model.ObjectTargetId), "Источник и назначение должны различаться.");
            if (parameter.IsCatalogCommand) ValidateCatalogPorts(parameter.Context.Entry(model), model.PortType, model.StartPort, model.EndPort);
            else (model.StartPort, model.EndPort) = RuleRanges.Ports(model.PortType, model.StartPort, model.EndPort);
        });
        Register<RuleUserNet>(async (model, state, parameter) =>
        {
            if (parameter.IsCatalogCommand && state == EntityState.Modified && parameter.Context.Entry(model).Property(x => x.ItSystemId).IsModified &&
                await parameter.Context.Set<RuleUserNetAccess>().AnyAsync(link => link.UserNetId == model.Id &&
                    !(link.Ip.Vm != null && link.Ip.Vm.ItSystemId == model.ItSystemId || link.Ip.Cluster != null && link.Ip.Cluster.ItSystemId == model.ItSystemId)))
                throw new ValidationException(nameof(model.ItSystemId), "IP в связанных доступах принадлежит другой ИТ-системе.");
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<RuleUserNetAccess>(x => x.UserNetId.Equals(model.Id), RuleUserNet.OBJECT_NAME);
            }
        });
        Register<RuleUserNetAccess>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted) return;
            await ValidateAssignedIps(parameter, model.IpId);
            if (parameter.IsCatalogCommand && (state == EntityState.Added || parameter.Context.Entry(model).Property(x => x.IpId).IsModified ||
                parameter.Context.Entry(model).Property(x => x.UserNetId).IsModified))
            {
                var rules = parameter.Context.Set<RuleUserNet>().Where(rule => rule.Id == model.UserNetId);
                if (!await parameter.Context.Set<Ip>().AnyAsync(ip => ip.Id == model.IpId && rules.Any(rule =>
                    ip.Vm != null && ip.Vm.ItSystemId == rule.ItSystemId ||
                    ip.Cluster != null && ip.Cluster.ItSystemId == rule.ItSystemId)))
                    throw new Extensions.ValidationException([new ValidationError { Field = nameof(model.IpId),
                        Message = "Выберите IP виртуальной машины или кластера из ИТ-системы правила." }]);
            }
            if (parameter.IsCatalogCommand) ValidateCatalogPorts(parameter.Context.Entry(model), model.PortType, model.StartPort, model.EndPort);
            else (model.StartPort, model.EndPort) = RuleRanges.Ports(model.PortType, model.StartPort, model.EndPort);
        });
        Register<ShdDiskType>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<HardwareShd>(x => x.DiskTypeId.Equals(model.Id), ShdDiskType.OBJECT_NAME);
            }
        });
        Register<ShdLun>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<VmDisk>(x => x.LunId.Equals(model.Id), ShdLun.OBJECT_NAME);
                await parameter.Context.NeverDeleteUsed<ShdLunCluster>(x => x.LunId == model.Id, ShdLun.OBJECT_NAME);
            }
        });
        Register<ShdLunCluster>(async (model, state, parameter) =>
        {
            if (parameter.IsCatalogCommand && state is EntityState.Added or EntityState.Modified &&
                await parameter.Context.Set<ShdLunCluster>().AnyAsync(link => link.Id != model.Id && link.LunId == model.LunId && link.ClusterId == model.ClusterId))
                throw new Extensions.ValidationException([new ValidationError { Field = nameof(model.ClusterId), Message = "Этот LUN уже привязан к кластеру." }]);
        });
        Register<ShdTier>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<HardwareShd>(x => x.TierId.Equals(model.Id), ShdTier.OBJECT_NAME);
            }
        });
        Register<Team>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<ItSystemTeam>(x => x.TeamId.Equals(model.Id), Team.OBJECT_NAME);
                await parameter.Context.NeverDeleteUsed<HardwareMain>(x => x.TeamId.Equals(model.Id), Team.OBJECT_NAME);
                await parameter.Context.NeverDeleteUsed<TeamUser>(x => x.TeamId.Equals(model.Id), Team.OBJECT_NAME);
                await parameter.Context.NeverDeleteUsed<RoleTeam>(x => x.TeamId.Equals(model.Id), Team.OBJECT_NAME);
                await parameter.Context.NeverDeleteUsed<Agreement>(x => x.TeamId.Equals(model.Id), Team.OBJECT_NAME);

                foreach (var item in await parameter.Context.Set<TeamUser>().Where(x => x.TeamId.Equals(model.Id)).ToArrayAsync()) parameter.Context.Set<TeamUser>().Remove(item);
            }

            if (state == EntityState.Added)
            {
                if (model.GroupId.HasValue) await UpdateGroupTeam(model.GroupId.Value);
            }

            if (state == EntityState.Modified)
            {
                var entry = parameter.Context.Entry(model);
                var groupProperty = entry.Property(x => x.GroupId);
                if (groupProperty.IsModified) await UpdateGroupTeam(model.GroupId);
            }

            async Task UpdateGroupTeam(Guid? groupId)
            {
                if (groupId.HasValue)
                {
                    var group = (await parameter.ActiveDirectory.GetAttributesFromCollection($"(&(objectCategory=group)(objectGUID=\\{string.Join("\\", groupId.Value.ToByteArray().Select(b => b.ToString("X2")))}))", ["objectGUID", "whenChanged", "sAMAccountName"]))
                        .Select(x => new { Id = new Guid((byte[])x["objectGUID"]!), UpdatedUtc = (DateTime)x["whenChanged"]!, Name = (string)x["sAMAccountName"]! }).FirstOrDefault()
                        ?? throw new ValidationException(nameof(model.GroupId), "Группа не найдена.");
                    var (childGroups, users) = await parameter.ActiveDirectory.GetChildGroupsAndUsers(groupId.Value);

                    var teamGroup = await parameter.Context.Set<TeamGroup>().FirstOrDefaultAsync(x => x.Id.Equals(groupId.Value));
                    if (teamGroup == null)
                    {
                        parameter.Context.Add(new TeamGroup
                        {
                            Id = groupId.Value,
                            UpdatedUtc = group.UpdatedUtc,
                            Name = group.Name,
                            ChildGroups = [.. childGroups.Select(x => new TeamChildGroup { Key = x.Key, UpdatedUtc = x.Value })]
                        });
                    }
                    else
                    {
                        teamGroup.UpdatedUtc = group.UpdatedUtc;
                        teamGroup.Name = group.Name;
                        teamGroup.ChildGroups = [.. childGroups.Select(x => new TeamChildGroup { Key = x.Key, UpdatedUtc = x.Value })];
                    }

                    var dbUsers = await parameter.Context.Set<TeamUser>().Where(x => x.TeamId.Equals(model.Id)).ToArrayAsync();
                    var exceptUsers = dbUsers.ExceptBy(users.Keys, x => x.UserId).ToArray();
                    if (parameter.IsCatalogCommand && exceptUsers.Length > 0)
                        throw new ValidationException(nameof(model.GroupId), "Сначала отдельно удалите участников команды, отсутствующих в новой группе.");
                    foreach (var exceptUser in exceptUsers) parameter.Context.Set<TeamUser>().Remove(exceptUser);
                    foreach (var user in users)
                    {
                        var db = dbUsers.FirstOrDefault(x => x.UserId.Equals(user.Key));
                        if (db == null) parameter.Context.Set<TeamUser>().Add(new TeamUser { TeamId = model.Id, UserId = user.Key, Groups = user.Value });
                        else
                        {
                            db.TeamId = model.Id;
                            db.UserId = user.Key;
                            db.Groups = user.Value;
                        }
                    }
                }
                else
                {
                    var members = await parameter.Context.Set<TeamUser>().Where(x => x.TeamId == model.Id).ToArrayAsync();
                    foreach (var member in members) member.Groups = null;
                }
            }
        });
        Register<Vm>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                foreach (var item in await parameter.Context.Set<VmOwner>().Where(x => x.VmId.Equals(model.Id)).ToArrayAsync()) parameter.Context.Set<VmOwner>().Remove(item);
                foreach (var item in await parameter.Context.Set<VmDisk>().Where(x => x.VmId.Equals(model.Id)).ToArrayAsync()) parameter.Context.Set<VmDisk>().Remove(item);
                foreach (var item in await parameter.Context.Set<Ip>().Where(x => x.VmId.HasValue && x.VmId.Value.Equals(model.Id)).ToArrayAsync()) parameter.Context.Set<Ip>().Remove(item);
                foreach (var item in await parameter.Context.Set<VmAlias>().Where(x => x.VmId.Equals(model.Id)).ToArrayAsync()) parameter.Context.Set<VmAlias>().Remove(item);
                foreach (var item in await parameter.Context.Set<VmSoftware>().Where(x => x.VmId.Equals(model.Id)).ToArrayAsync()) parameter.Context.Set<VmSoftware>().Remove(item);
                foreach (var item in await parameter.Context.Set<VmAdmin>().Where(x => x.VmId.Equals(model.Id)).ToArrayAsync()) parameter.Context.Set<VmAdmin>().Remove(item);
            }

            if (state is EntityState.Added or EntityState.Modified)
            {
                if ((model.TypeId == EnumVmType.Physical.ToGuid() && model.VirtualizationClusterId.HasValue) ||
                    (model.TypeId == EnumVmType.Virtual.ToGuid() && model.ServerId.HasValue))
                    throw new Extensions.ValidationException([new ValidationError { Field = nameof(Vm.TypeId), Message = "Тип ВМ несовместим с выбранным размещением." }]);

                if (model.ServerId is Guid serverId && (state == EntityState.Added || parameter.Context.Entry(model).Property(vm => vm.ServerId).IsModified))
                {
                    var blade = EnumHardwareType.ServerBlade.ToGuid();
                    var available = await parameter.Context.Set<HardwareServer>().AnyAsync(server =>
                        server.Id == serverId && server.Hardware.Model.TypeId == blade && (server.Vm == null || server.Vm.Id == model.Id));
                    if (!available)
                        throw new Extensions.ValidationException([new ValidationError { Field = nameof(Vm.ServerId), Message = "Выберите свободный blade-сервер." }]);
                }
            }
        });
        Register<Cluster>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                if (await parameter.Context.Set<Vm>().AnyAsync(vm => vm.ClusterId == model.Id))
                    throw new Extensions.ValidationException([new ValidationError { Field = nameof(Cluster.Vms), Message = "Перед удалением кластера отвяжите от него все ВМ." }]);

                foreach (var item in await parameter.Context.Set<Ip>().Where(x => x.ClusterId.HasValue && x.ClusterId.Value.Equals(model.Id)).ToArrayAsync()) parameter.Context.Set<Ip>().Remove(item);
                foreach (var item in await parameter.Context.Set<VmDnsName>().Where(x => x.ClusterId.Equals(model.Id)).ToArrayAsync()) parameter.Context.Set<VmDnsName>().Remove(item);
                foreach (var item in await parameter.Context.Set<VmAlias>().Where(x => x.ClusterId.HasValue && x.ClusterId.Value.Equals(model.Id)).ToArrayAsync()) parameter.Context.Set<VmAlias>().Remove(item);
            }
        });
        Register<VmAlias>((model, state, _) =>
        {
            if (state is EntityState.Added or EntityState.Modified && (model.VmId.HasValue == model.ClusterId.HasValue ||
                (model.VmId ?? model.ClusterId) is Guid id && (id == Guid.Empty || id == DefaultGuid.ND)))
                throw new Extensions.ValidationException([new ValidationError { Field = nameof(VmAlias.VmId), Message = "Для алиаса выберите либо ВМ, либо кластер." }]);
            return Task.CompletedTask;
        });
        Register<VmDisk>(async (model, state, parameter) =>
        {
            if (state == EntityState.Added)
            {
                if (await parameter.Context.Set<VmDisk>().AnyAsync(x => x.VmId.Equals(model.VmId) && x.LunId.Equals(model.LunId) && x.Number.Equals(model.Number)))
                    throw new Extensions.ValidationException([new ValidationError { Field = nameof(VmDisk.Number), Message = "У этой ВМ уже есть диск с таким номером на выбранном LUN." }]);
            }
        });
        Register<VmFunction>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<Vm>(x => x.FunctionId.Equals(model.Id), VmFunction.OBJECT_NAME);
            }
        });
        Register<VmType>(async (model, state, parameter) =>
        {
            if (state == EntityState.Added)
            {
                if (!VmTypeGuid.GetList().Contains(model.Id)) throw new ValidationException(nameof(model.Id), "Тип сервера должен быть в перечислении.");
            }

            if (state == EntityState.Deleted)
            {
                if (VmTypeGuid.GetList().Contains(model.Id))
                    throw new Extensions.ValidationException([new ValidationError { Field = nameof(VmType.Id), Message = "Системный тип сервера удалить нельзя." }]);
                await parameter.Context.NeverDeleteUsed<Vm>(x => x.TypeId.Equals(model.Id), VmType.OBJECT_NAME);
            }
        });
        Register<VmVirtualizationCluster>(async (model, state, parameter) =>
        {
            if (state == EntityState.Deleted)
            {
                await parameter.Context.NeverDeleteUsed<HardwareServer>(x => x.ClusterId.Equals(model.Id), VmVirtualizationCluster.OBJECT_NAME);
                await parameter.Context.NeverDeleteUsed<Vm>(x => x.VirtualizationClusterId.HasValue && x.VirtualizationClusterId.Value.Equals(model.Id), VmVirtualizationCluster.OBJECT_NAME);

                await parameter.Context.NeverDeleteUsed<ShdLunCluster>(x => x.ClusterId == model.Id, VmVirtualizationCluster.OBJECT_NAME);
            }
        });
    }

    private static string? RestrictedRoleName(Guid roleId) => roleId switch
    {
        var id when id == EnumRole.AllUser.ToGuid() => DefaultService.ALL_USERS,
        var id when id == EnumRole.OwnerItSystem.ToGuid() => DefaultService.OWNER_IT_SYSTEM,
        var id when id == EnumRole.ManagerItSystem.ToGuid() => "Ответственный ИТ-системы",
        _ => null
    };

    private static void ValidateCatalogPorts(EntityEntry entry, EnumPortType protocol, int? start, int? end)
    {
        if (entry.State != EntityState.Added && !entry.Property(nameof(RuleServerNet.PortType)).IsModified && !entry.Property(nameof(RuleServerNet.StartPort)).IsModified &&
            !entry.Property(nameof(RuleServerNet.EndPort)).IsModified) return;
        // Базовый контроллер проверяет права и исходные значения полей, присланных в команде.
        if (!Enum.IsDefined(protocol) || RuleRanges.Ports(protocol, start, end) != (start, end))
            throw new Extensions.ValidationException([new ValidationError { Field = nameof(RuleServerNet.PortType),
                Message = "Протокол и диапазон портов не согласованы. Проверьте актуальные значения." }]);
    }

    private static async Task ValidateAssignedIps(Parameter parameter, params Guid?[] ids)
    {
        var keys = ids.OfType<Guid>().ToArray();
        if (keys.Length == 0) return;
        var reserved = await parameter.Context.Set<Ip>().Where(ip => keys.Contains(ip.Id) && ip.TicketId != null).ToListAsync();
        // During approval EF returns the tracked IP with its new owner.
        if (reserved.Any(ip => ip.TicketId.HasValue))
            throw new ValidationException(nameof(Ip.Address), "Зарезервированный IP ещё не назначен хосту.");
    }

    private static readonly Dictionary<Type, Func<IModel, EntityState, Parameter, Task>> _beforeSaveHooks = [];
    private static readonly Dictionary<Type, Func<IModel, EntityState, Parameter, Task>> _afterSaveHooks = [];

    public static void Register<T>(Func<T, EntityState, Parameter, Task>? beforeSave = null, Func<T, EntityState, Parameter, Task>? afterSave = null) where T : IModel
    {
        if (beforeSave != null) _beforeSaveHooks[typeof(T)] = (model, state, parameter) => beforeSave((T)model, state, parameter);
        if (afterSave != null) _beforeSaveHooks[typeof(T)] = (model, state, parameter) => afterSave((T)model, state, parameter);
    }

    internal static Task InvokeBeforeSave<T>(T model, EntityState entityState, Parameter parameter) where T : IModel
    {
        if (_beforeSaveHooks.TryGetValue(model.GetType(), out var hook)) return hook(model, entityState, parameter);
        return Task.CompletedTask;
    }

    internal static Task InvokeAfterSave<T>(T model, EntityState entityState, Parameter parameter) where T : IModel
    {
        if (_afterSaveHooks.TryGetValue(model.GetType(), out var hook)) return hook(model, entityState, parameter);
        return Task.CompletedTask;
    }
}
