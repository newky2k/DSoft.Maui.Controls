using System.ComponentModel;
using System.Globalization;
using System.Reflection;

namespace DSoft.Maui.Controls;

/// <summary>
/// Picks a value by <see cref="DSFormFactor.Current"/> and updates it when the form factor changes, for example
/// <c>{dsoft:OnFormFactor Phone=20, Tablet=100}</c>. It produces a binding, so it only works on bindable properties.
/// </summary>
[ContentProperty(nameof(Default))]
[RequireService([typeof(IProvideValueTarget)])]
public sealed class OnFormFactorExtension : IMarkupExtension<BindingBase>
{
    /// <summary>Used for a form factor that has no value of its own.</summary>
    public object Default { get; set; }

    /// <summary>The value for <see cref="FormFactor.Phone"/>.</summary>
    public object Phone { get; set; }

    /// <summary>The value for <see cref="FormFactor.Tablet"/>.</summary>
    public object Tablet { get; set; }

    public BindingBase ProvideValue(IServiceProvider serviceProvider)
        => Binding.Create(static (DSFormFactor.FormFactorSource source) => source.Current, BindingMode.OneWay,
            new ValueConverter(Phone ?? Default, Tablet ?? Default, serviceProvider?.GetService(typeof(IProvideValueTarget)) as IProvideValueTarget),
            source: DSFormFactor.Source);

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => ProvideValue(serviceProvider);

    private sealed class ValueConverter : IValueConverter
    {
        private readonly object _phone;
        private readonly object _tablet;
        private readonly Setter _setter;
        private readonly object _targetProperty;
        private TypeConverter _typeConverter;

        public ValueConverter(object phone, object tablet, IProvideValueTarget target)
        {
            _phone = phone;
            _tablet = tablet;
            _setter = target?.TargetObject as Setter;
            _targetProperty = target?.TargetProperty;
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var result = value is FormFactor.Tablet ? _tablet : _phone;

            // Nothing set for this form factor: leave the property at its own default.
            if (result is null)
            {
                return BindableProperty.UnsetValue;
            }

            if (result is not string text || targetType.IsAssignableFrom(typeof(string)))
            {
                return result;
            }

            // XAML hands the values over as text. Always read them the XAML way, whatever language the device uses.
            _typeConverter ??= FindPropertyConverter() ?? TypeDescriptor.GetConverter(targetType);
            return _typeConverter.CanConvertFrom(typeof(string)) ? _typeConverter.ConvertFromInvariantString(text) : result;
        }

        // Some properties, such as Grid.ColumnDefinitions and Label.FontSize, name their own converter instead of leaving it to the type.
        private TypeConverter FindPropertyConverter()
        {
            MemberInfo member = (_setter?.Property ?? _targetProperty) switch
            {
                // Attached properties have no property to look at, so MAUI puts the attribute on the getter.
                BindableProperty property => (MemberInfo)property.DeclaringType.GetProperty(property.PropertyName,
                        BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    ?? property.DeclaringType.GetMethod("Get" + property.PropertyName, [typeof(BindableObject)]),
                PropertyInfo property => property,
                _ => null,
            };

            var typeName = member?.GetCustomAttribute<TypeConverterAttribute>()?.ConverterTypeName;
            return string.IsNullOrEmpty(typeName) || Type.GetType(typeName) is not { } type
                ? null
                : Activator.CreateInstance(type) as TypeConverter;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }
}
